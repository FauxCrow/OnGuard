using TMPro;
using UnityEngine;

public class PoseBridge : MonoBehaviour
{
    [Header("Grace & Hold Tuning")]
    [SerializeField] private float releaseGraceDuration = 0.20f;
    [SerializeField] private float minHoldDuration = 0.10f;

    [SerializeField] private TextMeshProUGUI poseText;

    private bool rawPoseValid;
    private bool reportedDefensive;
    private float invalidTimer;
    private float activeDefensiveTimer;

    // Hook this to your BodyPoseAlignmentDetector's "pose matched / active" event
    public void OnPoseMatched()
    {
        rawPoseValid = true;
        invalidTimer = 0f;

        if (!reportedDefensive)
        {
            reportedDefensive = true;
            activeDefensiveTimer = 0f;
            SetPoseDefensive();
        }
    }

    // Hook this to your BodyPoseAlignmentDetector's "pose unmatched / exited" event
    public void OnPoseUnmatched()
    {
        rawPoseValid = false;
    }

    private void Update()
    {
        if (!reportedDefensive) return;

        activeDefensiveTimer += Time.deltaTime;

        if (!rawPoseValid)
        {
            invalidTimer += Time.deltaTime;

            if (activeDefensiveTimer >= minHoldDuration && invalidTimer >= releaseGraceDuration)
            {
                reportedDefensive = false;
                invalidTimer = 0f;
                SetPoseRelaxed();
            }
        }
        else
        {
            invalidTimer = 0f;
        }
    }

    private void SetPoseDefensive()
    {
        poseText.text = "Current Pose: Defensive";
        GameManager.Instance?.SetDefensivePose(true);
    }

    private void SetPoseRelaxed()
    {
        poseText.text = "Current Pose: Relaxed";
        GameManager.Instance?.SetDefensivePose(false);
    }
}
