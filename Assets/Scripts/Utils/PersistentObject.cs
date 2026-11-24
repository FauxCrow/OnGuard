using UnityEngine;

public class PersistentObject : MonoBehaviour
{
    public static PersistentObject Instance { get; private set; }

    void Awake()
    {
        // If an instance already exists and it's not this one, destroy this copy
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Set the active instance and protect it from deletion
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
