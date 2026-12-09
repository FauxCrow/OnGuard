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
    [Tooltip("Base score for a valid block before reaction-time bonus.")]
    [SerializeField] private float baseBlockScore = 70f;

    [Tooltip("Extra points awarded for fast reactions up to maxBlockScore.")]
    [SerializeField] private float reactionBonusMax = 30f;

    [Tooltip("Dodge score is half of max possible score (50 on a 100 scale).")]
    [SerializeField] private float dodgeScore = 50f;

    [SerializeField] private float hitScore = 0f;

    [Header("Reaction Time Window (Seconds)")]
    [Tooltip("Reaction time at or below this gets the full reaction bonus.")]
    [SerializeField] private float idealReactionTime = 0.25f;

    [Tooltip("Reaction time at or above this gets zero reaction bonus.")]
    [SerializeField] private float slowReactionTime = 1.10f;

    [Header("Live Readouts (Debug / UI)")]
    [SerializeField] private float averageScore = 0f;
    [SerializeField] private int totalAttacksEvaluated = 0;

    [Header("Hit Counters")]
    [SerializeField] private int totalBlocked = 0;
    [SerializeField] private int totalDodged = 0;
    [SerializeField] private int totalHit = 0;

    [SerializeField] private AudioSource successSound;

    // Maps an attack ID to the timestamp (Time.time) when the attack telegraph/start began
    private readonly Dictionary<int, float> activeAttackStartTimes = new Dictionary<int, float>();
    private readonly List<AttackRecord> history = new List<AttackRecord>();

    private EnvironmentLoader environmentLoader;

    public float AverageScore => averageScore;
    public int TotalAttacksEvaluated => totalAttacksEvaluated;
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
        averageScore = 0f;
    }

    private float CalculateScore(DefenseOutcome outcome, float reactionTime)
    {
        Debug.Log("Game Manager: " + outcome);
        switch (outcome)
        {
            case DefenseOutcome.Blocked:
                float speedFactor = 1f - Mathf.InverseLerp(idealReactionTime, slowReactionTime, reactionTime);
                float blockTotal = baseBlockScore + (reactionBonusMax * speedFactor);
                totalBlocked++;
                successSound.Play();
                return Mathf.Clamp(blockTotal, 0f, 100f);

            case DefenseOutcome.Dodged:
                totalDodged++;
                return Mathf.Clamp(dodgeScore, 0f, 100f);

            case DefenseOutcome.Hit:
            default:
                totalHit++;
                return Mathf.Clamp(hitScore, 0f, 100f);
        }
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
