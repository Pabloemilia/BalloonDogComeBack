using System;
using TMPro;
using UnityEngine;

public sealed class GameManager : MonoBehaviour
{
    public const string BestScorePreferenceKey = "BalloonDog.BestScore";
    private const string EndlessBestResetKey = "BalloonDog.BestScore.EndlessEconomy.v1";

    [Header("Optional UI References")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private TMP_Text endSummaryText;

    private bool isGameOver;
    private BalloonDogContinuePrompt continuePrompt;
    private BalloonDogDeathAnimation deathAnimation;
    private bool runStarted, scoringStarted;
    private ScoreController missionScore;
    private float elapsedRunSeconds;
    private bool rewardsSettled;
    private bool doubleRewardClaimed;
    public bool IsContinuePending { get; private set; }
    public bool IsResultFinalized => isGameOver && !IsContinuePending;

    public static GameManager Instance { get; private set; }
    public static int BestScore
    {
        get
        {
            // Reset the prototype record once, never on every launch or replay.
            if (PlayerPrefs.GetInt(EndlessBestResetKey, 0) != 1)
            {
                PlayerPrefs.SetInt(BestScorePreferenceKey, 0);
                PlayerPrefs.SetInt(EndlessBestResetKey, 1);
                BalloonDogOnline.Save();
            }
            return Mathf.Max(0, PlayerPrefs.GetInt(BestScorePreferenceKey, 0));
        }
    }
    public bool IsRunning => runStarted && !isGameOver && Time.timeScale > 0f;
    public bool IsGameOver => isGameOver;
    public int LastScore { get; private set; }
    public double LastDistance { get; private set; }
    public int LastCoinsReward { get; private set; }
    public bool IsDoubleRewardClaimed => doubleRewardClaimed;
    public string LastEndReason { get; private set; } = string.Empty;
    public string LastEndTitle { get; private set; } = string.Empty;
    public string LastEndSummary { get; private set; } = string.Empty;

    public event Action GameEnded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = BalloonDogSceneFlow.IsBusy ? 0f : 1f;

        if (endPanel != null)
        {
            endPanel.SetActive(false);
        }
    }

    public void ConfigureEndPanel(
        GameObject panel,
        TMP_Text titleText,
        TMP_Text summaryText)
    {
        endPanel = panel;
        endTitleText = titleText;
        endSummaryText = summaryText;

        if (!isGameOver && endPanel != null)
        {
            endPanel.SetActive(false);
        }
    }

    private string BuildEndSummary() =>
        BalloonDogLanguage.Translate(LastEndReason ?? string.Empty) + "\n" +
        BalloonDogLanguage.Translate("SCORE") + ": " + LastScore + "\n" +
        BalloonDogLanguage.Translate("BEST") + ": " + BestScore;

    public void TriggerGameOver(string reason = "OUT OF AIR")
    {
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;
        GameAudioController.SetRunMusic(false);
        SnapshotRun();
        LastEndReason = reason;
        LastEndTitle = BalloonDogLanguage.Translate("GAME OVER");
        LastEndSummary = BuildEndSummary();
        IsContinuePending = true;
        Time.timeScale = 0f;
        CameraShakeController.ShakeGlobal(0.32f, 0.18f);
        MainMenuController.VibrateIfEnabled();
        deathAnimation = GetComponent<BalloonDogDeathAnimation>();
        if (deathAnimation == null) deathAnimation = gameObject.AddComponent<BalloonDogDeathAnimation>();
        PlayerRunner player = FindAnyObjectByType<PlayerRunner>();
        bool animated = false;
        try
        {
            animated = player != null && deathAnimation.Play(player.transform, FinishDeath);
        }
        catch (Exception error)
        {
            // A visual-only failure must never leave the frozen run without UI.
            deathAnimation.Restore();
            Debug.LogWarning("Death animation skipped: " + error.Message, this);
        }
        if (!animated) FinishDeath();
    }

    private void FinishDeath()
    {
        // A restart, early result or revive must never open a stale offer.
        if (!IsContinuePending) return;
        continuePrompt ??= GetComponent<BalloonDogContinuePrompt>();
        if (continuePrompt == null) continuePrompt = gameObject.AddComponent<BalloonDogContinuePrompt>();
        continuePrompt.Show(this);
    }

    public void ExpireContinueOffer()
    {
        if (!IsContinuePending) return;
        IsContinuePending = false;
        deathAnimation?.Finish();
        if (continuePrompt != null) continuePrompt.Close();
        SaveBestScore(LastScore);
        SettleRunRewards();
        LastEndSummary = BuildEndSummary();
        ShowEndPanel(LastEndTitle, LastEndSummary);
        Time.timeScale = 0f;
        GameEnded?.Invoke();
    }

    // Only the rewarded-ad success callback may resume the current run.
    public void CompleteRewardedContinue()
    {
        if (!IsContinuePending) return;
        AirController air = FindAnyObjectByType<AirController>();
        PlayerRunner runner = FindAnyObjectByType<PlayerRunner>();
        if (air == null || runner == null) { ExpireContinueOffer(); return; }
        IsContinuePending = false;
        isGameOver = false;
        if (continuePrompt != null) continuePrompt.Close();
        if (endPanel != null) endPanel.SetActive(false);
        GameAudioController.SetRunMusic(true);
        air.RestoreAfterContinue();
        runner.RestoreAfterContinue();
        runner.GetComponent<BalloonSizeController>()?.SnapToCurrentAir();
        deathAnimation?.Restore();
        Time.timeScale = 1f;
    }

    public void RestartGame()
    {
        deathAnimation?.Restore();
        SettleBeforeLeaving();
        BalloonDogSceneFlow.ReloadGame(true);
    }

    public void ReturnToMainMenu()
    {
        deathAnimation?.Restore();
        SettleBeforeLeaving();
        BalloonDogSceneFlow.ReloadGame(false);
    }

    public void BeginRun()
    {
        if (runStarted || (Application.isPlaying && !BalloonDogOnline.Ready)) return;
        runStarted = true;
        GameAudioController.SetRunMusic(true);
        missionScore = FindAnyObjectByType<ScoreController>();
        BeginScoredRun();
    }

    internal void BeginScoredRun()
    {
        if (!runStarted || scoringStarted || isGameOver || (missionScore != null && missionScore.InTutorial)) return;
        scoringStarted = true;
        BalloonDogMissions.BeginRun();
    }

    private void Update()
    {
        if (!scoringStarted || isGameOver || Time.deltaTime <= 0f) return;
        elapsedRunSeconds += Time.deltaTime;
        int coins = missionScore != null ? BalloonDogEconomy.CalculateRunCoins(missionScore.DistanceTravelled) : 0;
        BalloonDogMissions.TickRun(Time.deltaTime, coins);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) BalloonDogMissions.Save();
    }

    private void OnApplicationQuit() => BalloonDogMissions.Save();

    private void SnapshotRun()
    {
        ScoreController scoreController = FindAnyObjectByType<ScoreController>();
        LastScore = scoreController != null ? scoreController.CurrentScore : 0;
        LastDistance = scoreController != null ? scoreController.DistanceTravelled : 0d;
    }

    private void SettleRunRewards()
    {
        if (rewardsSettled) return;
        rewardsSettled = true;
        if (runStarted && !scoringStarted) return;
        if (runStarted && LastScore > 0 && elapsedRunSeconds > 0f)
            BalloonDogScores.Record(LastScore, LastDistance, elapsedRunSeconds);
        LastCoinsReward = BalloonDogEconomy.CalculateRunCoins(LastDistance);
        BalloonDogMissions.EndRun(LastCoinsReward);
        // Run payouts are coins; permanent mission milestones can also award gems.
        BalloonDogEconomy.AddCoins(LastCoinsReward);
    }

    private void SettleBeforeLeaving()
    {
        if (rewardsSettled || !runStarted && !isGameOver) return;
        if (!isGameOver) SnapshotRun();
        SaveBestScore(LastScore);
        SettleRunRewards();
    }

    public bool TryClaimDoubleRunReward()
    {
        if (!IsResultFinalized || !rewardsSettled || doubleRewardClaimed
            || LastCoinsReward == 0) return false;
        doubleRewardClaimed = true;
        BalloonDogEconomy.AddCoins(LastCoinsReward);
        return true;
    }

    private static void SaveBestScore(int score)
    {
        if (score <= BestScore)
        {
            return;
        }

        PlayerPrefs.SetInt(BestScorePreferenceKey, score);
        BalloonDogOnline.Save();
    }

    private void ShowEndPanel(string title, string summary)
    {
        if (endTitleText != null)
        {
            endTitleText.text = title;
        }

        if (endSummaryText != null)
        {
            endSummaryText.text = summary;
        }

        if (endPanel != null)
        {
            endPanel.transform.SetAsLastSibling();
            endPanel.SetActive(true);
        }
        else
        {
            Debug.LogWarning($"{title} - {summary}", this);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
