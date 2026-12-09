using System;
using UnityEngine;

public class StopGestureEventEmitter : MonoBehaviour
{
    public static event Action OnStopGesture;

    public void StopGesture()
    {
        OnStopGesture?.Invoke();
    }
}
