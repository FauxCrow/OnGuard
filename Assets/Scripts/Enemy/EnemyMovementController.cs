using UnityEngine;

// Used to control enemy movement
public class EnemyMovementController : MonoBehaviour
{
    [Header("Target & Movement")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform target;

    [Header("Facing & Spacing")]
    [SerializeField] private float turnSpeed = 8f;
    [SerializeField] private float minDistanceToPlayer = 1.2f;
    [SerializeField] private float targetArrivalDistance = 0.25f;

    [Header("Movement & Animation")]
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float frontDotThreshold = 0.05f;
    [SerializeField] private string forwardSpeedParam = "ForwardSpeed";
    [SerializeField] private float animDampTime = 0.15f;

    private Animator animator; 
    private bool isRetreatingToTarget;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        target = GameObject.FindWithTag("EnemyTarget").transform;
        player = GameObject.FindWithTag("Player").transform;
    }

    private void Update()
    {
        FacePlayer();

        if (target == null)
        {
            SetForwardSpeed(0f);
            return;
        }

        Vector3 currentPos = FlatXZ(transform.position);
        Vector3 targetPos = FlatXZ(target.position);

        // Check if the enemy is too close to the player and should retreat to 'target'
        if (player != null)
        {
            float distToPlayer = Vector3.Distance(currentPos, FlatXZ(player.position));
            if (distToPlayer < minDistanceToPlayer)
            {
                isRetreatingToTarget = true;
            }
        }

        Vector3 toTarget = targetPos - currentPos;
        float distToTarget = toTarget.magnitude;

        // Stop once arrived at 'target'
        if (distToTarget <= targetArrivalDistance)
        {
            isRetreatingToTarget = false;
            SetForwardSpeed(0f);
            return;
        }

        Vector3 moveDir = toTarget / distToTarget;
        Vector3 flatForward = FlatXZ(transform.forward).normalized;

        // Since the enemy faces the player, 'target' being behind the enemy means 'target' is closer to/behind the player
        float forwardDot = Vector3.Dot(flatForward, moveDir);

        // Move toward 'target' at a controlled speed
        transform.position += moveDir * (moveSpeed * Time.deltaTime);

        if (isRetreatingToTarget || forwardDot < -frontDotThreshold)
        {
            SetForwardSpeed(-1f);
        }
        else
        {
            SetForwardSpeed(1f);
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
        animator.SetFloat(forwardSpeedParam, value, animDampTime, Time.deltaTime);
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
        }

        if (target != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(target.position, targetArrivalDistance);
            Gizmos.DrawLine(transform.position, target.position);
        }
    }
}
