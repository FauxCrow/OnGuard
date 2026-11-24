using UnityEngine;

[CreateAssetMenu(fileName = "Sandbox", menuName = "Scriptable Objects/SandboxSettings")]
public class SandboxLevelSettings : ScriptableObject
{
    public Level environment; // tells environment loader which setting it should load

    public Difficulty difficulty; // tells enemy how difficult it should be

    public Weapon weapon; // tells enemy if it should be holding a weapon
}

public enum Level
{
    ALLEY,
    VOIDDECK
}

public enum Difficulty
{
    EASY,
    MEDIUM,
    HARD
}

public enum Weapon
{
    NONE,
    KNIFE
}
