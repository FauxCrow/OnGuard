using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class EndGame : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyAttackController attackController;
    [SerializeField] private TextMeshProUGUI performanceText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private CanvasGroup fightingCanvasGroup;
    [SerializeField] private GameObject warningText;
    [SerializeField] private TextMeshProUGUI poseText;

    private Coroutine warningRoutine;

    [Header("Grade Thresholds (0 - 100 scale)")]
    [Tooltip("Average score at or above this value earns an A.")]
    [SerializeField] private float gradeAThreshold = 80f;

    [Tooltip("Average score at or above this value (and below A) earns a B.")]
    [SerializeField] private float gradeBThreshold = 55f;

    private bool roundEnded = false;

    public event Action<DefenseGrade, float> OnRoundGraded;

    private void OnEnable()
    {
        StopGestureEventEmitter.OnStopGesture += EndSignal;
    }

    private void OnDisable()
    {
        StopGestureEventEmitter.OnStopGesture -= EndSignal;
    }

    private void Start()
    {
        
    }

    public void ResetRoundState()
    {
        roundEnded = false;
    }

    public void SetAttackController(EnemyAttackController enemyAttackController)
    {
        attackController = enemyAttackController;
    }

    public void EndSignal()
    {
        if (roundEnded) return;
        if (attackController == null) return;
        if (!attackController.canLeave)
        {
            warningRoutine = StartCoroutine(FlashWarning());
            return;
        }

        roundEnded = true;
        fightingCanvasGroup.gameObject.SetActive(false);
        attackController.EndAttacks();

        GameManager manager = GameManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("EndGame: GameManager.Instance is null.");
            return;
        }

        if (manager.TotalAttacksEvaluated == 0)
        {
            Debug.Log("EndGame: No attacks were evaluated. Grade: N/A");
            return;
        }

        float avgScore = manager.AverageScore;
        DefenseGrade grade = CalculateGrade(avgScore);

        int blocked = manager.TotalBlocked;
        int dodged = manager.TotalDodged;
        int hit = manager.TotalHit;
        float totalDefenseTime = manager.TotalDefensiveTimeSeconds;

        performanceText.text = "Final Grade: " + grade + "\nDodged: " + dodged + " | Blocked: " + blocked + " | Hit: " + hit + "\nDefensive Position Time: " + totalDefenseTime.ToString("F1") + "s\n\nPlease wait as we return to lobby...";

        canvasGroup.gameObject.SetActive(true);

        StartCoroutine(Fade(1f, 1f));

        Debug.Log($"EndGame: Average Score = {avgScore:F1} | Grade = {grade}");
        OnRoundGraded?.Invoke(grade, avgScore);

        manager.ResetScores();
    }

    public DefenseGrade CalculateGrade(float averageScore)
    {
        if (averageScore >= gradeAThreshold)
        {
            return DefenseGrade.A;
        }

        if (averageScore >= gradeBThreshold)
        {
            return DefenseGrade.B;
        }

        return DefenseGrade.C;
    }

    public IEnumerator Fade(float targetAlpha, float duration)
    {
        if (canvasGroup == null) yield break;

        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;

        yield return new WaitForSeconds(5f);

        GameManager.Instance.ReturnLobby();
    }

    public IEnumerator FlashWarning()
    {
        warningText.SetActive(true);
        yield return new WaitForSeconds(2.0f);
        warningText.SetActive(false);
    }
}

public enum DefenseGrade
{
    A,
    B,
    C
}

