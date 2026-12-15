using System;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;
using Unity.Services.Leaderboards.Model;

namespace BalloonScores;

public sealed class ModuleSetup : ICloudCodeSetup
{
    public void Setup(ICloudCodeConfig config) => config.AddGameApiClient();
}

public class Scores
{
    // Reject impossible runs. The game awards 10 points per metre plus pickup/combo bonuses.
    [CloudCodeFunction("Submit")]
    public async Task<bool> Submit(IExecutionContext context, IGameApiClient client,
        int score, double distance, double seconds, string skin, long ended)
    {
        var now = DateTimeOffset.UtcNow;
        if (string.IsNullOrEmpty(context.PlayerId) || score <= 0 || !double.IsFinite(distance)
            || !double.IsFinite(seconds) || distance < 0 || seconds <= 0 || seconds > 86400
            || distance > 40 * seconds + 10 || score < Math.Round(distance * 10)
            || score > distance * 1250 + 2000 || ended <= 0 || ended > now.ToUnixTimeSeconds() + 300
            || string.IsNullOrEmpty(skin) || skin.Length > 64) return false;

        var entry = new AddLeaderboardScore(score, new { skin });
        async Task Write(string board) =>
            await client.Leaderboards.AddLeaderboardPlayerScoreAsync(context, context.ServiceToken,
                Guid.Parse(context.ProjectId), board, context.PlayerId, entry);

        // KeepBest makes retries idempotent, even after partial network failures.
        await Write("balloon_global");
        var monday = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));
        if (DateTimeOffset.FromUnixTimeSeconds(ended).UtcDateTime >= monday)
            await Write("balloon_weekly");
        return true;
    }
}
