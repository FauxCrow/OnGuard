using System.Collections;
using UnityEngine;

public class VRFader : MonoBehaviour
{
    public static VRFader Instance { get; private set; }

    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float distanceFromCamera = 0.5f;

    private Transform _targetCamera;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }

    public void BindToCamera(Transform cameraTransform)
    {
        _targetCamera = cameraTransform;
        SnapToTargetCamera();
    }

    public void RefreshMainCamera()
    {
        if (Camera.main != null)
        {
            _targetCamera = Camera.main.transform;
            SnapToTargetCamera();
        }
    }

    private void LateUpdate()
    {
        if (canvasGroup == null || canvasGroup.alpha <= 0.001f) return;

        if (_targetCamera == null && Camera.main != null)
        {
            _targetCamera = Camera.main.transform;
        }

        SnapToTargetCamera();
    }

    private void SnapToTargetCamera()
    {
        if (_targetCamera == null) return;

        transform.position = _targetCamera.position + _targetCamera.forward * distanceFromCamera;
        transform.rotation = Quaternion.LookRotation(transform.position - _targetCamera.position);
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
    }
}
