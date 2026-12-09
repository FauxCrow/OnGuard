using TMPro;
using UnityEngine;

public class MenuSettings : MonoBehaviour
{
    public static MenuSettings Instance { get; private set; }

    [SerializeField] private SandboxLevelSettings baseMenuData;

    private SandboxLevelSettings currentMenuData;
    public SandboxLevelSettings ActiveSettings => currentMenuData;

    private EnvironmentLoader environmentLoader;

    public TextMeshProUGUI screenUI;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        environmentLoader = GetComponent<EnvironmentLoader>();

        if (baseMenuData != null)
        {
            currentMenuData = Instantiate(baseMenuData);
        }

        UpdateScreen();
    }

    // Setter functions - used by user interface to change menu settings
    public void ChangeLevel(int levelIndex)
    {
        if (currentMenuData != null)
        {
            Debug.Log("Level Select Triggered. Change to: " + (Level)levelIndex);
            currentMenuData.environment = (Level)levelIndex;
            UpdateScreen();
        }
    }

    public void ChangeDifficulty()
    {
        if (currentMenuData != null)
        {
            if (currentMenuData.difficulty == Difficulty.EASY)
            {
                currentMenuData.difficulty = Difficulty.MEDIUM;
            }
            else if (currentMenuData.difficulty == Difficulty.MEDIUM)
            {
                currentMenuData.difficulty = Difficulty.HARD;
            }
            else
            {
                currentMenuData.difficulty = Difficulty.EASY;
            }

            Debug.Log("Difficulty Selector Triggered. Change to: " + currentMenuData.difficulty);
            UpdateScreen();
        }
    }

    public void ToggleWeapon()
    {
        if (currentMenuData != null)
        {
            if (currentMenuData.weapon == Weapon.NONE)
            {
                currentMenuData.weapon = Weapon.KNIFE;
            }
            else
            {
                currentMenuData.weapon = Weapon.NONE;
            }

            Debug.Log("Weapon Toggle Triggered. Change to: " + currentMenuData.weapon);
            UpdateScreen();
        }
    }

    // Called when level has begun
    public void StartLevel()
    {
        if (environmentLoader == null)
        {
            environmentLoader = GetComponent<EnvironmentLoader>();
        }

        Level targetLevel = currentMenuData != null ? currentMenuData.environment : Level.ALLEY;
        environmentLoader.LoadFightAndEnvironment("FightScene", targetLevel);
    }

    public void SetScreen(TextMeshProUGUI textUI)
    {
        screenUI = textUI;
        UpdateScreen();
    }

    public void UpdateScreen()
    {
        Debug.Log("Updating Screen.");
        screenUI.text = $"Mode: {currentMenuData.difficulty}\r\nWeapon: {currentMenuData.weapon}\r\nPlace: {currentMenuData.environment}";
    }
}