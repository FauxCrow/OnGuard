using UnityEngine;
using UnityEngine.InputSystem;

public class DebugActions : MonoBehaviour
{
    public MenuSettings menuSettings;
    public InputAction startAction;
    public InputAction endAction;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        startAction.performed += ctx => StartLevel();
        endAction.performed += ctx => EndGame();
    }

    private void OnEnable()
    {
        startAction.Enable();
        endAction.Enable();
    }
    private void OnDisable()
    {
        startAction.Disable();
        endAction.Disable();
    }

    private void StartLevel()
    {
        menuSettings.StartLevel();
    }

    private void EndGame()
    {
        EndGame endGame = GameObject.FindWithTag("EndGame").GetComponent<EndGame>();
        endGame.EndSignal();
    }
}
