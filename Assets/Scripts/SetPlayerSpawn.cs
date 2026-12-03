using UnityEngine;
using UnityEngine.InputSystem;

public class SetPlayerSpawn : MonoBehaviour
{
    [SerializeField] private Transform spawnLocation;
    [SerializeField] private Transform ovrCameraRig;

    private void Start()
    {
        if (ovrCameraRig == null)
        {
            Debug.Log("Debug: OVR Does Not Exist.");
        }

        if (spawnLocation != null)
        {
            ResetPosition();
        }
    }

    public void ResetPosition()
    {
        Debug.Log("Debug: Reset Position.");
        ovrCameraRig.SetPositionAndRotation(spawnLocation.position, spawnLocation.rotation);
    }
}
