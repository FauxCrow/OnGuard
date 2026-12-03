using UnityEngine;

public class EndGame : MonoBehaviour
{
    private void OnEnable() => StopGestureEventEmitter.OnStopGesture += ChangeSomething;
    private void OnDisable() => StopGestureEventEmitter.OnStopGesture -= ChangeSomething;

    private void ChangeSomething()
    {
        Debug.Log($"Step.");
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void EndSignal()
    {
        // TODO: Show text on the screen saying you have left the game, check canLeave bool if its a good time to leave now in AttackController
    }
}
