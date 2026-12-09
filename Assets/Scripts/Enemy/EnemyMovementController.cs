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

    // Tracks actual applied step displacement in world XZ so movement never snaps or double-counts
    private Vector3 appliedStepOffset = Vector3.zero;
    private float currentStepScalar = 0f;
    private float targetStepScalar = 0f;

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
        targetStepScalar = attackStepDistance;
    }

    public void EndAttackStep()
    {
        isAttacking = false;
        targetStepScalar = -recoverStepDistance;
    }

    public void ClearStepOffset()
    {
        isAttacking = false;
        targetStepScalar = 0f;
    }

    private void Update()
    {
        FacePlayer();

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 currentPos = FlatXZ(transform.position);

        // Remove previously applied step offset so base movement and step offset stay cleanly separated
        Vector3 basePos = currentPos - appliedStepOffset;
        Vector3 desiredBasePos = basePos;

        // Only move toward/away from 'target' when not mid-attack step
        if (!isAttacking && target != null)
        {
            Vector3 targetPos = FlatXZ(target.position);
            float distToPlayerFromBase = player != null
                ? Vector3.Distance(basePos, FlatXZ(player.position))
                : float.MaxValue;

            if (distToPlayerFromBase < minDistanceToPlayer)
            {
                isRetreatingToTarget = true;
            }

            Vector3 toTarget = targetPos - basePos;
            float distToTarget = toTarget.magnitude;

            if (distToTarget > targetArrivalDistance)
            {
                Vector3 moveDir = toTarget / distToTarget;
                float step = Mathf.Min(moveSpeed * dt, distToTarget);
                desiredBasePos = basePos + moveDir * step;
            }
            else
            {
                isRetreatingToTarget = false;
            }
        }

        // Advance step scalar smoothly
        currentStepScalar = Mathf.MoveTowards(currentStepScalar, targetStepScalar, stepSpeed * dt);

        // Compute desired step offset from desiredBasePos toward player
        Vector3 desiredStepOffset = Vector3.zero;
        if (player != null && Mathf.Abs(currentStepScalar) > 0.0001f)
        {
            Vector3 toPlayer = FlatXZ(player.position) - desiredBasePos;
            float distToPlayer = toPlayer.magnitude;

            if (distToPlayer > 0.0001f)
            {
                Vector3 towardPlayerDir = toPlayer / distToPlayer;
                float clampedScalar = currentStepScalar;

                if (clampedScalar > 0f)
                {
                    float maxForward = Mathf.Max(0f, distToPlayer - playerStopBuffer);
                    clampedScalar = Mathf.Min(clampedScalar, maxForward);
                }

                desiredStepOffset = towardPlayerDir * clampedScalar;
            }
        }

        // Smoothly interpolate appliedStepOffset to avoid directional snapping when player moves
        appliedStepOffset = Vector3.Lerp(appliedStepOffset, desiredStepOffset, Mathf.Clamp01(stepSpeed * 4f * dt));

        Vector3 finalFlatPos = desiredBasePos + appliedStepOffset;
        Vector3 frameDisplacement = finalFlatPos - currentPos;

        transform.position = new Vector3(finalFlatPos.x, transform.position.y, finalFlatPos.z);

        Vector3 flatForward = FlatXZ(transform.forward);
        if (flatForward.sqrMagnitude > 0.0001f)
        {
            flatForward.Normalize();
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