using System;
using UnityEngine;

public class StopGestureEventEmitter : MonoBehaviour
{
    public static event Action OnStopGesture;

    void StopGesture()
    {
        OnStopGesture?.Invoke();
    }
}
