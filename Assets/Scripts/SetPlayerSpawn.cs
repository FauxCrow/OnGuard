using System.Collections;
using UnityEngine;

public class SetPlayerSpawn : MonoBehaviour
{
    [SerializeField] private Transform spawnLocation;
    [SerializeField] private Transform ovrCameraRig;
    [SerializeField] private Transform centerEyeAnchor;

    [SerializeField] private int waitFramesAfterLoad = 5;

    private void Awake()
    {
        if (centerEyeAnchor == null && ovrCameraRig != null)
        {
            Transform found = ovrCameraRig.Find("TrackingSpace/CenterEyeAnchor");
            if (found != null) centerEyeAnchor = found;
        }
    }

    private IEnumerator Start()
    {
        if (ovrCameraRig == null || spawnLocation == null) yield break;

        for (int i = 0; i <= waitFramesAfterLoad; i++)
        {
            ResetPosition();
            yield return null;
        }
    }

    public void ResetPosition()
    {
        if (ovrCameraRig == null || spawnLocation == null) return;
        if (centerEyeAnchor != null)
        {
            float currentYaw = centerEyeAnchor.eulerAngles.y;
            float desiredYaw = spawnLocation.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(currentYaw, desiredYaw);
            ovrCameraRig.Rotate(0f, yawDelta, 0f, Space.World);
        }
        else
        {
            ovrCameraRig.rotation = Quaternion.Euler(0f, spawnLocation.eulerAngles.y, 0f);
        }

        Vector3 targetPos = spawnLocation.position;
        if (centerEyeAnchor != null)
        {
            Vector3 eyeOffsetXZ = centerEyeAnchor.position - ovrCameraRig.position;
            eyeOffsetXZ.y = 0f;
            targetPos -= eyeOffsetXZ;
        }

        targetPos.y = spawnLocation.position.y;
        ovrCameraRig.position = targetPos;
    }
}