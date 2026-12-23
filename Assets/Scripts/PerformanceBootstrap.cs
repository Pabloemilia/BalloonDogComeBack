using UnityEngine;

public sealed class PerformanceBootstrap : MonoBehaviour
{
    [SerializeField, Min(30)] private int targetFrameRate = 60;

    // Unknown memory sizes should retain the standard profile.
    internal static bool UseBudgetGraphics => Application.isMobilePlatform &&
        SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 3072;

    private void Awake()
    {
        Application.targetFrameRate = UseBudgetGraphics ? 30 : targetFrameRate;
        QualitySettings.vSyncCount = 0;
    }
}
