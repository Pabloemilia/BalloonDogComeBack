using System;
using UnityEngine;

[DefaultExecutionOrder(-200)]
public sealed class AirController : MonoBehaviour
{
    [Header("Air Settings")]
    [SerializeField, Min(1f)] private float maxAir = 100f;
    [SerializeField, Min(0f)] private float startingAir = 100f;
    [SerializeField] private bool startWithFullAir = true;

    [Header("Optional Reference")]
    [SerializeField] private GameManager gameManager;

    private float currentAir;
    private bool ranOutOfAir;
    private float continueProtectionUntil;

    public float CurrentAir => currentAir;
    public float MaxAir => maxAir;
    public float NormalizedAir => maxAir <= 0f ? 0f : currentAir / maxAir;
    public bool IsEmpty => currentAir <= 0f;
    public bool IsDamageProtected => Time.time < continueProtectionUntil;

    public event Action<float, float> AirChanged;

    private void Awake()
    {
        maxAir = Mathf.Max(1f, maxAir);
        currentAir = startWithFullAir
            ? maxAir
            : Mathf.Clamp(startingAir, 0f, maxAir);
        ranOutOfAir = false;
    }

    private void Start()
    {
        ResolveGameManager();
        NotifyAirChanged();

        if (currentAir <= 0f)
        {
            TriggerOutOfAir("OUT OF AIR");
        }
    }

    public void Configure(GameManager manager)
    {
        gameManager = manager;
    }

    public void ConfigureStartAir(float maximum, float startAmount, bool alwaysStartFull)
    {
        maxAir = Mathf.Max(1f, maximum);
        startingAir = Mathf.Clamp(startAmount, 0f, maxAir);
        startWithFullAir = alwaysStartFull;
    }

    public void ResetToFull()
    {
        ranOutOfAir = false;
        currentAir = maxAir;
        NotifyAirChanged();
    }

    public void RestoreAfterContinue()
    {
        ResetToFull();
        // Grace time lets the player move clear of the obstacle that killed them.
        continueProtectionUntil = Time.time + 2f;
    }

    public bool HasAir(float requiredAmount)
    {
        return currentAir >= Mathf.Max(0f, requiredAmount);
    }

    public bool TrySpendAir(float amount)
    {
        if (amount <= 0f)
        {
            return true;
        }

        if (!HasAir(amount) || ranOutOfAir)
        {
            return false;
        }

        RemoveAir(amount);
        return true;
    }

    public void RemoveAir(float amount)
    {
        if (amount <= 0f || ranOutOfAir || Time.time < continueProtectionUntil)
        {
            return;
        }

        SetAir(currentAir - amount);
    }

    public void AddAir(float amount)
    {
        if (amount <= 0f || ranOutOfAir)
        {
            return;
        }

        SetAir(currentAir + amount);
    }

    public void EmptyAir(string reason = "BALLOON POPPED")
    {
        if (ranOutOfAir || Time.time < continueProtectionUntil)
        {
            return;
        }

        currentAir = 0f;
        NotifyAirChanged();
        TriggerOutOfAir(reason);
    }

    private void SetAir(float newAir)
    {
        currentAir = Mathf.Clamp(newAir, 0f, maxAir);
        NotifyAirChanged();

        if (currentAir <= 0f)
        {
            TriggerOutOfAir("OUT OF AIR");
        }
    }

    private void NotifyAirChanged()
    {
        AirChanged?.Invoke(currentAir, maxAir);
    }

    private void TriggerOutOfAir(string reason)
    {
        if (ranOutOfAir)
        {
            return;
        }

        ranOutOfAir = true;
        ResolveGameManager();

        if (gameManager != null)
        {
            gameManager.TriggerGameOver(reason);
        }
        else
        {
            Debug.LogError("AirController: GameManager bulunamadı.", this);
        }
    }

    private void ResolveGameManager()
    {
        gameManager ??= GameManager.Instance;
        gameManager ??= FindAnyObjectByType<GameManager>();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        maxAir = Mathf.Max(1f, maxAir);
        startingAir = Mathf.Clamp(startingAir, 0f, maxAir);
    }
#endif
}
