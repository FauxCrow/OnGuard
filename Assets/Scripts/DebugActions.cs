using UnityEngine;
using UnityEngine.InputSystem;

public class DebugActions : MonoBehaviour
{
    public MenuSettings menuSettings;
    public InputAction startAction;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        startAction.performed += ctx => StartLevel();
    }

    private void OnEnable() => startAction.Enable();
    private void OnDisable() => startAction.Disable();

    private void StartLevel()
    {
        menuSettings.StartLevel();
    }

}
