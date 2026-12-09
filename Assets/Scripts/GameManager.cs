using System;
using System.Collections.Generic;
using UnityEngine;

public enum DefenseOutcome
{
    Hit,
    Dodged,
    Blocked
}

[Serializable]
public struct AttackRecord
{
    public int attackId;
    public DefenseOutcome outcome;
    public float reactionTimeSeconds;
    public float score; // Normalized 0 to 100
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Score Weights (0 - 100 scale)")]
    [SerializeField] private float baseBlockScore = 70f;
    [SerializeField] private float reactionBonusMax = 30f;
    [SerializeField] private float dodgeScore = 50f;
    [SerializeField] private float hitScore = 0f;

    [Header("Reaction Time Window (Seconds)")]
    [SerializeField] private float idealReactionTime = 0.25f;
    [SerializeField] private float slowReactionTime = 1.10f;

    [Header("Defensive Stance Multiplier")]
    [Range(0f, 1f)]
    [SerializeField] private float minDefensiveRatioForBonus = 0.40f;
    [SerializeField] private float maxDefensiveMultiplier = 1.25f;
    [SerializeField] private bool allowScoreAboveHundred = false;

    [Header("Live Readouts (Debug / UI)")]
    [SerializeField] private float averageScore = 0f;
    [SerializeField] private int totalAttacksEvaluated = 0;
    [SerializeField] private bool isInDefensivePose = false;
    [SerializeField] private float accumulatedDefensiveTime = 0f;

    [Header("Hit Counters")]
    [SerializeField] private int totalBlocked = 0;
    [SerializeField] private int totalDodged = 0;
    [SerializeField] private int totalHit = 0;

    [SerializeField] private AudioSource successSound;

    private readonly Dictionary<int, float> activeAttackStartTimes = new Dictionary<int, float>();
    private readonly List<AttackRecord> history = new List<AttackRecord>();

    private float currentStanceStartTime = 0f;
    private float sessionStartTime = 0f;
    private float frozenSessionDuration = 0f;
    private bool isSessionRunning = false;

    private EnvironmentLoader environmentLoader;

    public float AverageScore => averageScore;
    public int TotalAttacksEvaluated => totalAttacksEvaluated;
    public bool IsInDefensivePose => isInDefensivePose;
    public int TotalBlocked => totalBlocked;
    public int TotalDodged => totalDodged;
    public int TotalHit => totalHit;
    public IReadOnlyList<AttackRecord> History => history;

    public event Action<AttackRecord, float> OnAttackScored;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    public float TotalDefensiveTimeSeconds
    {
        get
        {
            if (!isInDefensivePose) return accumulatedDefensiveTime;
            return accumulatedDefensiveTime + Mathf.Max(0f, Time.time - currentStanceStartTime);
        }
    }

    public float ActiveSessionDuration
    {
        get
        {
            if (!isSessionRunning) return frozenSessionDuration;
            return frozenSessionDuration + Mathf.Max(0f, Time.time - sessionStartTime);
        }
    }

    public float DefensiveTimeRatio
    {
        get
        {
            float duration = ActiveSessionDuration;
            if (duration <= 0.01f) return 0f;
            return Mathf.Clamp01(TotalDefensiveTimeSeconds / duration);
        }
    }
    public float CurrentDefensiveMultiplier
    {
        get
        {
            float ratio = DefensiveTimeRatio;
            if (ratio <= minDefensiveRatioForBonus) return 1f;

            float denom = Mathf.Max(0.0001f, 1f - minDefensiveRatioForBonus);
            float t = Mathf.Clamp01((ratio - minDefensiveRatioForBonus) / denom);
            return Mathf.Lerp(1f, maxDefensiveMultiplier, t);
        }
    }

    public void StartSessionTimer()
    {
        sessionStartTime = Time.time;
        frozenSessionDuration = 0f;
        isSessionRunning = true;
    }

    public void StopSessionTimer()
    {
        if (!isSessionRunning) return;
        frozenSessionDuration += Mathf.Max(0f, Time.time - sessionStartTime);
        isSessionRunning = false;
    }

    public void SetDefensivePose(bool defensive)
    {
        if (isInDefensivePose == defensive) return;

        float now = Time.time;
        if (defensive)
        {
            isInDefensivePose = true;
            currentStanceStartTime = now;
        }
        else
        {
            accumulatedDefensiveTime += Mathf.Max(0f, now - currentStanceStartTime);
            isInDefensivePose = false;
        }
    }

    public void BeginAttackWindow(int attackId)
    {
        activeAttackStartTimes[attackId] = Time.time;
    }

    public void ResolveAttack(int attackId, DefenseOutcome outcome)
    {
        float startTime;
        if (!activeAttackStartTimes.TryGetValue(attackId, out startTime))
        {
            // Fallback if BeginAttackWindow wasn't called for this ID
            startTime = Time.time;
        }
        else
        {
            activeAttackStartTimes.Remove(attackId);
        }

        float reactionTime = Mathf.Max(0f, Time.time - startTime);
        float calculatedScore = CalculateScore(outcome, reactionTime);

        AttackRecord record = new AttackRecord
        {
            attackId = attackId,
            outcome = outcome,
            reactionTimeSeconds = reactionTime,
            score = calculatedScore
        };

        history.Add(record);
        RecalculateAverage();

        OnAttackScored?.Invoke(record, averageScore);
    }

    public void ResetScores()
    {
        activeAttackStartTimes.Clear();
        history.Clear();
        totalAttacksEvaluated = totalBlocked = totalDodged = totalHit = 0;
        accumulatedDefensiveTime = 0f;
        if (isInDefensivePose)
        {
            currentStanceStartTime = Time.time;
        }
        averageScore = 0f;
        StartSessionTimer();
    }

    private float CalculateScore(DefenseOutcome outcome, float reactionTime)
    {
        Debug.Log("Game Manager: " + outcome);

        float baseScore;
        switch (outcome)
        {
            case DefenseOutcome.Blocked:
                float speedFactor = 1f - Mathf.InverseLerp(idealReactionTime, slowReactionTime, reactionTime);
                baseScore = baseBlockScore + (reactionBonusMax * speedFactor);
                totalBlocked++;
                if (successSound != null) successSound.Play();
                break;

            case DefenseOutcome.Dodged:
                baseScore = dodgeScore;
                totalDodged++;
                break;

            case DefenseOutcome.Hit:
            default:
                baseScore = hitScore;
                totalHit++;
                break;
        }

        // Apply defensive pose multiplier at the end of scoring
        float finalScore = baseScore * CurrentDefensiveMultiplier;
        return allowScoreAboveHundred ? Mathf.Max(0f, finalScore) : Mathf.Clamp(finalScore, 0f, 100f);
    }

    private void RecalculateAverage()
    {
        totalAttacksEvaluated = history.Count;
        if (totalAttacksEvaluated == 0)
        {
            averageScore = 0f;
            return;
        }

        float sum = 0f;
        for (int i = 0; i < totalAttacksEvaluated; i++)
        {
            sum += history[i].score;
        }

        averageScore = sum / totalAttacksEvaluated;
    }

    public void ReturnLobby()
    {
        if (environmentLoader == null)
        {
            environmentLoader = GetComponent<EnvironmentLoader>();
        }

        environmentLoader.LoadMainMenuScene();
    }
}
