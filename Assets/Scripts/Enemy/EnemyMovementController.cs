using UnityEngine;

public class EnemyMovementController : MonoBehaviour
{
    [Header("Target & Movement")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform target;

    [Header("Facing & Spacing")]
    [SerializeField] private float turnSpeed = 8f;
    [SerializeField] private float minDistanceToPlayer = 1.2f;
    [SerializeField] private float targetArrivalDistance = 0.25f;

    [Header("Attack & Recovery Steps")]
    [SerializeField] private float attackStepDistance = 0.5f;
    [SerializeField] private float recoverStepDistance = 0.45f;
    [SerializeField] private float stepSpeed = 2.2f;
    [SerializeField] private float playerStopBuffer = 0.75f;

    [Header("Movement & Animation")]
    [SerializeField] private float moveSpeed = 1.0f;
    [SerializeField] private float deadzoneSpeed = 0.1f;
    [SerializeField] private string forwardSpeedParam = "ForwardSpeed";
    [SerializeField] private float animDampTime = 0.15f;

    private Animator animator;
    private bool isRetreatingToTarget;
    private bool isAttacking;
    private float currentStepOffset; // Positive = step toward player, Negative = step away from player
    private float targetStepOffset;
    private Vector3 previousStepDelta;

    public bool IsAttacking => isAttacking;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        if (target == null)
        {
            GameObject targetObj = GameObject.FindGameObjectWithTag("EnemyTarget");
            if (targetObj != null) target = targetObj.transform;
        }

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
    }

    public void StartAttackStep()
    {
        isAttacking = true;
        isRetreatingToTarget = false;
        targetStepOffset = attackStepDistance;
    }

    public void EndAttackStep()
    {
        isAttacking = false;
        targetStepOffset = -recoverStepDistance;
    }

    public void ClearStepOffset()
    {
        isAttacking = false;
        targetStepOffset = 0f;
    }

    private void Update()
    {
        FacePlayer();

        Vector3 currentPos = FlatXZ(transform.position);
        Vector3 flatForward = FlatXZ(transform.forward).normalized;

        currentStepOffset = Mathf.MoveTowards(currentStepOffset, targetStepOffset, stepSpeed * Time.deltaTime);

        Vector3 stepDelta = Vector3.zero;
        if (player != null && Mathf.Abs(currentStepOffset) > 0.0001f)
        {
            Vector3 toPlayerFlat = FlatXZ(player.position) - currentPos;
            float distToPlayer = toPlayerFlat.magnitude;
            Vector3 towardPlayerDir = distToPlayer > 0.0001f ? (toPlayerFlat / distToPlayer) : flatForward;

            float maxAllowedForwardStep = Mathf.Max(0f, distToPlayer - playerStopBuffer);
            float clampedStep = currentStepOffset > 0f
                ? Mathf.Min(currentStepOffset, maxAllowedForwardStep)
                : currentStepOffset;

            stepDelta = towardPlayerDir * clampedStep;
        }

        Vector3 baseMoveDelta = Vector3.zero;

        // Stop moving toward 'target' while attacking so the attack step isn't pulled off-course
        if (!isAttacking && target != null)
        {
            Vector3 targetPos = FlatXZ(target.position);
            float distToPlayer = player != null ? Vector3.Distance(currentPos, FlatXZ(player.position)) : float.MaxValue;

            if (distToPlayer < minDistanceToPlayer)
            {
                isRetreatingToTarget = true;
            }

            Vector3 toTarget = targetPos - currentPos;
            float distToTarget = toTarget.magnitude;

            if (distToTarget > targetArrivalDistance)
            {
                Vector3 moveDir = toTarget / distToTarget;
                baseMoveDelta = moveDir * (moveSpeed * Time.deltaTime);
            }
            else
            {
                isRetreatingToTarget = false;
            }
        }

        Vector3 desiredPos = currentPos + baseMoveDelta;
        if (player != null)
        {
            desiredPos = currentPos + baseMoveDelta + (stepDelta - previousStepDelta);
        }

        Vector3 frameDisplacement = desiredPos - currentPos;
        transform.position += frameDisplacement;
        previousStepDelta = stepDelta;

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 velocity = frameDisplacement / dt;
        float signedForwardSpeed = Vector3.Dot(velocity, flatForward);

        if (Mathf.Abs(signedForwardSpeed) < deadzoneSpeed)
        {
            SetForwardSpeed(0f);
        }
        else
        {
            float normalizedSpeed = Mathf.Clamp(signedForwardSpeed / Mathf.Max(moveSpeed, 0.01f), -1f, 1f);
            SetForwardSpeed(normalizedSpeed);
        }
    }

    private void FacePlayer()
    {
        if (player == null) return;

        Vector3 toPlayer = FlatXZ(player.position) - FlatXZ(transform.position);
        if (toPlayer.sqrMagnitude < 0.0001f) return;

        Quaternion desiredRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, turnSpeed * Time.deltaTime);
    }

    private void SetForwardSpeed(float value)
    {
        if (animator != null)
        {
            animator.SetFloat(forwardSpeedParam, value, animDampTime, Time.deltaTime);
        }
    }

    private static Vector3 FlatXZ(Vector3 v)
    {
        return new Vector3(v.x, 0f, v.z);
    }

    private void OnDrawGizmosSelected()
    {
        if (player != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(player.position, minDistanceToPlayer);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(player.position, playerStopBuffer);
        }

        if (target != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(target.position, targetArrivalDistance);
            Gizmos.DrawLine(transform.position, target.position);
        }
    }
}