using UnityEngine;

public class EnemyTargetPos : MonoBehaviour
{
    [Header("Target & Line Constraint")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float stopDistanceFromPlayer = 0.75f;
    [SerializeField] private float jitterDeadzone = 0.1f;
    [SerializeField] private bool lockYToOriginal = true;

    [Header("Attack Step Settings")]
    [SerializeField] private float attackStepDistance = 0.25f;
    [SerializeField] private float moveSpeed = 10f;

    private Vector3 originalPosition;
    private Vector3 currentBasePosition;
    private float currentStepOffset = 0f;
    private float targetStepOffset = 0f;

    private void Awake()
    {
        originalPosition = transform.position;
        currentBasePosition = transform.position;

        if (playerTransform == null && Camera.main != null)
        {
            playerTransform = Camera.main.transform;
        }
    }

    private void LateUpdate()
    {
        if (playerTransform == null) return;

        Vector3 origin = originalPosition;
        Vector3 playerPos = playerTransform.position;

        if (lockYToOriginal)
        {
            playerPos.y = origin.y;
        }

        Vector3 lineDirection = playerPos - origin;
        float lineLength = lineDirection.magnitude;

        Vector3 desiredBasePosition;

        if (lineLength <= 0.0001f)
        {
            desiredBasePosition = origin;
        }
        else
        {
            Vector3 dirNormalized = lineDirection / lineLength;
            float distanceAlongLine = Mathf.Max(0f, lineLength - stopDistanceFromPlayer);
            distanceAlongLine = Mathf.Clamp(distanceAlongLine, 0f, lineLength);

            desiredBasePosition = origin + dirNormalized * distanceAlongLine;
        }

        // Deadzone check: only update base position if outside jitterDeadzone
        if (Vector3.Distance(currentBasePosition, desiredBasePosition) > jitterDeadzone)
        {
            currentBasePosition = desiredBasePosition;
        }

        currentStepOffset = Mathf.MoveTowards(currentStepOffset, targetStepOffset, moveSpeed * Time.deltaTime);

        Vector3 stepDir = lineLength > 0.0001f ? (playerPos - origin).normalized : transform.forward;
        Vector3 finalPosition = currentBasePosition + stepDir * currentStepOffset;

        transform.position = Vector3.Lerp(transform.position, finalPosition, moveSpeed * Time.deltaTime);
    }

    public void StartAttackStep()
    {
        targetStepOffset = attackStepDistance;
    }

    public void EndAttackStep()
    {
        targetStepOffset = 0f;
    }

    public void ClearStepOffset()
    {
        targetStepOffset = 0f;
        currentStepOffset = 0f;
    }

    public void ResetToOriginalPosition()
    {
        currentBasePosition = originalPosition;
        ClearStepOffset();
        transform.position = originalPosition;
    }
}
