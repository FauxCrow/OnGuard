using UnityEngine;

[RequireComponent(typeof(Animator))]
public class EnemyHeadLookAt : MonoBehaviour
{
    [SerializeField] private Transform lookTarget;
    [SerializeField, Range(0f, 1f)] private float overallWeight = 1f;
    [SerializeField, Range(0f, 1f)] private float bodyWeight = 0.15f;
    [SerializeField, Range(0f, 1f)] private float headWeight = 0.9f;
    [SerializeField, Range(0f, 1f)] private float eyesWeight = 1f;
    [SerializeField, Range(0f, 1f)] private float clampWeight = 0.5f;

    private Animator _animator;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        if (lookTarget == null && Camera.main != null)
        {
            lookTarget = Camera.main.transform;
        }
    }

    public void SetLookTarget(Transform target)
    {
        lookTarget = target;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (_animator == null) return;

        if (lookTarget == null && Camera.main != null)
        {
            lookTarget = Camera.main.transform;
        }

        if (lookTarget == null)
        {
            _animator.SetLookAtWeight(0f);
            return;
        }

        _animator.SetLookAtWeight(overallWeight, bodyWeight, headWeight, eyesWeight, clampWeight);
        _animator.SetLookAtPosition(lookTarget.position);
    }
}