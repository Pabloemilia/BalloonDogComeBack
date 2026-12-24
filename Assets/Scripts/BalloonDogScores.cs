using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using Unity.Services.Leaderboards.Exceptions;
using UnityEngine;

internal static class BalloonDogScores
{
    private const string Prefix = "BalloonDog.Rank.";
    private const string Lifetime = Prefix + "Global";
    private const string Weekly = Prefix + "Weekly";
    private const string Alias = Prefix + "Alias";
    private static Task upload, joining;
    private static TaskCompletionSource<bool> login;
    internal const int LoginTimeoutSeconds = 30;
    internal static async Task DrainWrites()
    {
        if (joining != null && !joining.IsCompleted) await joining;
        if (upload != null && !upload.IsCompleted) await upload;
    }
    private static float nextRetry;

#if UNITY_EDITOR
    // A local scene test must not upload or replace the editor user's pending run.
    private static bool offlineSceneTest;
    internal static bool EditorTest => offlineSceneTest;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReadSceneTestMode()
    {
        const string key = "BalloonDog.Tests.OfflinePlay";
        offlineSceneTest = UnityEditor.SessionState.GetBool(key, false);
        UnityEditor.SessionState.EraseBool(key);
    }
#endif

    internal static void Tick()
    {
        if (Time.realtimeSinceStartup < nextRetry) return;
        nextRetry = Time.realtimeSinceStartup + 60;
        if (Application.internetReachability != NetworkReachability.NotReachable) Retry();
    }

    [Serializable]
    internal class Run
    {
        public int score;
        public double distance, seconds;
        public long ended;
        public string skin;
        public bool pending;
    }

    internal sealed class Board
    {
        public List<LeaderboardEntry> rows;
        public LeaderboardEntry mine;
        public string playerId;
    }

    internal static string Name => PlayerPrefs.GetString(Alias, "");
    internal static long Monday(DateTimeOffset utc)
    {
        var day = utc.UtcDateTime.Date;
        return new DateTimeOffset(day.AddDays(-(((int)day.DayOfWeek + 6) % 7))).ToUnixTimeSeconds();
    }

    internal static Run Best(bool weekly)
    {
        var json = PlayerPrefs.GetString(weekly ? Weekly : Lifetime, "");
        if (string.IsNullOrEmpty(json)) return null;
        var run = JsonUtility.FromJson<Run>(json);
        return weekly && run.ended < Monday(DateTimeOffset.UtcNow) ? null : run;
    }

    internal static void Record(int score, double distance, double seconds)
    {
#if UNITY_EDITOR
        if (offlineSceneTest) return;
#endif
        Run run = new Run { score = score, distance = distance, seconds = seconds,
            ended = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), skin = BalloonDogEconomy.EquippedSkinId, pending = true };
        string json = JsonUtility.ToJson(run);
        if (score > (Best(false)?.score ?? 0)) PlayerPrefs.SetString(Lifetime, json);
        if (score > (Best(true)?.score ?? 0)) PlayerPrefs.SetString(Weekly, json);
        BalloonDogOnline.Save();
        Retry();
    }

    internal static void Retry()
    {
#if UNITY_EDITOR
        if (offlineSceneTest) return;
#endif
        if (BalloonDogOnline.Ready && Name.Length > 0 && (Best(false)?.pending == true || Best(true)?.pending == true))
            _ = Flush();
    }

    internal static Task Connect() => GetOrStartLogin(Authenticate);

    // Share a live attempt, never an expired one. Publish it before calling the
    // SDK because sign-in events can synchronously trigger other callers.
    private static Task GetOrStartLogin(Func<Task, Task> authenticate)
    {
        if (login != null && !login.Task.IsCompleted) return login.Task;
        var current = new TaskCompletionSource<bool>();
        login = current;
        _ = CompleteLogin(current, authenticate);
        // Leaderboard and deletion calls can run without the scene's sync watchdog.
        if (!current.Task.IsCompleted)
            _ = ExpireAfter(current.Task, LoginTimeoutSeconds * 1000);
        return current.Task;
    }

    private static async Task ExpireAfter(Task expected, int milliseconds)
    {
        await Task.Delay(milliseconds);
        ExpireLogin(expected);
    }

    internal static void ExpireLogin(Task expected)
    {
        if (expected != null && login?.Task == expected && !expected.IsCompleted)
            login.TrySetException(new TimeoutException("Guest login timed out."));
    }

    private static async Task CompleteLogin(TaskCompletionSource<bool> current, Func<Task, Task> authenticate)
    {
        try
        {
            await authenticate(current.Task);
            current.TrySetResult(true);
        }
        catch (Exception e) { current.TrySetException(e); }
    }

    private static async Task Authenticate(Task attempt)
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if (attempt.IsCompleted) return;
        var auth = AuthenticationService.Instance;
        if (!auth.IsAuthorized)
        {
            // The SDK owns the session token and serializes anonymous sign-ins.
            // Never force a pending sign-in back to SignedOut just to retry.
            if (auth.IsSignedIn) auth.SignOut();
            await auth.SignInAnonymouslyAsync();
        }
        if (attempt.IsCompleted) return;
        if (BalloonDogOnline.Ready && Name.Length > 0 && PlayerPrefs.GetString(Prefix + "Owner") != auth.PlayerId)
        {
            string player = auth.PlayerId;
            await auth.UpdatePlayerNameAsync(Name);
            if (attempt.IsCompleted) return;
            if (auth.PlayerId != player) throw new InvalidOperationException("Guest account changed.");
            PlayerPrefs.SetString(Prefix + "Owner", player);
            BalloonDogOnline.Save();
        }
    }

    internal static Task Join(string alias) => joining = JoinCore(alias);
    private static async Task JoinCore(string alias)
    {
        await Connect();
        await AuthenticationService.Instance.UpdatePlayerNameAsync(alias);
        PlayerPrefs.SetString(Alias, alias);
        PlayerPrefs.SetString(Prefix + "Owner", AuthenticationService.Instance.PlayerId);
        BalloonDogOnline.Save();
        await Flush();
    }

    private static Task Flush()
    {
        if (!BalloonDogOnline.Ready) return Task.CompletedTask;
        if (upload == null || upload.IsCompleted) upload = SendPending();
        return upload;
    }

    private static async Task SendPending()
    {
        try
        {
            await Connect();
            while (true)
            {
                var all = Best(false);
                var week = Best(true);
                Run run = all?.pending == true ? all : week?.pending == true ? week : null;
                if (run == null) break;
                bool accepted = await CloudCodeService.Instance.CallModuleEndpointAsync<bool>(
                    "BalloonScores", "Submit", new Dictionary<string,object>
                    {
                        ["score"] = run.score, ["distance"] = run.distance, ["seconds"] = run.seconds,
                        ["ended"] = run.ended, ["skin"] = run.skin
                    });
                // Never clear a better run that was recorded while this request was in flight.
                foreach (bool weekly in new[] { false, true })
                {
                    var current = Best(weekly);
                    if (current == null || current.score != run.score || current.ended != run.ended) continue;
                    if (!accepted) PlayerPrefs.DeleteKey(weekly ? Weekly : Lifetime);
                    else
                    {
                        current.pending = false;
                        PlayerPrefs.SetString(weekly ? Weekly : Lifetime, JsonUtility.ToJson(current));
                    }
                }
                BalloonDogOnline.Save();
            }
        }
        catch (Exception e) { Debug.LogWarning("Score sync pending: " + e.GetType().Name); }
    }

    internal static async Task<Board> Read(bool weekly)
    {
        await Connect();
        if (Name.Length > 0) await Flush();
        var board = new Board { playerId = AuthenticationService.Instance.PlayerId };
        string id = weekly ? "balloon_weekly" : "balloon_global";
        var api = LeaderboardsService.Instance;
        board.rows = (await api.GetScoresAsync(id, new GetScoresOptions { Limit = 100, IncludeMetadata = true })).Results;
        board.mine = board.rows.Find(x => x.PlayerId == board.playerId);
        if (board.mine == null && board.rows.Count >= 100)
        {
            try { board.mine = await api.GetPlayerScoreAsync(id, new GetPlayerScoreOptions { IncludeMetadata = true }); }
            catch (LeaderboardsException e) when (e.Reason == LeaderboardsExceptionReason.EntryNotFound) { }
        }
        return board;
    }
}
