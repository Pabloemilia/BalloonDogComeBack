using System;
using UnityEngine;

public sealed class ScoreController : MonoBehaviour
{
    [SerializeField, Min(1f)] private float pointsPerMeter = 10f;

    internal bool InTutorial { get; private set; }

    internal void SetTutorial(bool active)
    {
        InTutorial = active;
        startingZ = transform.position.z;
        originDistance = furthestDistance = 0;
        bonusScore = 0;
        lastReportedScore = -1;
    }

    private float startingZ;
    private int bonusScore;
    private double originDistance;
    private double furthestDistance;
    public double DistanceTravelled
    {
        get
        {
            if (InTutorial) return 0d;
            // Recoil cannot remove score or award the same road metres twice.
            furthestDistance = System.Math.Max(furthestDistance, originDistance + transform.position.z - startingZ);
            return furthestDistance;
        }
    }
    public void ShiftOrigin(float distance) { originDistance += distance; }
    private int lastReportedScore = -1;

    public int CurrentScore
    {
        get
        {
            return (int)System.Math.Min(int.MaxValue, System.Math.Round(DistanceTravelled * pointsPerMeter) + bonusScore);
        }
    }

    public event Action<int> ScoreChanged;

    private void Awake()
    {
        startingZ = transform.position.z;
    }

    private void Update()
    {
        int score = CurrentScore;
        if (score == lastReportedScore)
        {
            return;
        }

        lastReportedScore = score;
        ScoreChanged?.Invoke(score);
    }

    public void AddBonus(int amount)
    {
        if (InTutorial) return;
        bonusScore = (int)System.Math.Min(int.MaxValue, (long)bonusScore + Mathf.Max(0, amount));
        lastReportedScore = -1;
    }
}
