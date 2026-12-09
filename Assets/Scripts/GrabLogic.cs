using UnityEngine;

public class GrabLogic : MonoBehaviour
{
    public void StartLevel()
    {
        MenuSettings.Instance?.StartLevel();
    }
}
