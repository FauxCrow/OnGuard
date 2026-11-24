using UnityEngine;

public class MenuSettings : MonoBehaviour
{
    public static MenuSettings Instance { get; private set; }

    [SerializeField] private SandboxLevelSettings baseMenuData;

    private SandboxLevelSettings currentMenuData;
    public SandboxLevelSettings ActiveSettings => currentMenuData;

    private EnvironmentLoader environmentLoader;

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
    }

    // Setter functions - used by user interface to change menu settings
    public void ChangeLevel(Level level)
    {
        if (currentMenuData != null) currentMenuData.environment = level;
    }

    public void ChangeDifficulty(Difficulty difficulty)
    {
        if (currentMenuData != null) currentMenuData.difficulty = difficulty;
    }

    public void ChangeWeapon(Weapon weapon)
    {
        if (currentMenuData != null) currentMenuData.weapon = weapon;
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
}