using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnemySpawner : MonoBehaviour
{
    [Header("Spawn Point")]
    [SerializeField] private Transform spawnPoint;

    [Header("Enemy Profiles by Weapon & Difficulty")]
    [SerializeField] private WeaponEnemyProfile[] enemyProfiles;

    [Header("Fallback (Standalone FightScene Testing Only)")]
    [SerializeField] private bool spawnOnStartIfNoLoader = false;

    private bool hasSpawned;

    private void OnEnable()
    {
        EnvironmentLoader.OnEnvironmentReady += HandleEnvironmentReady;
    }

    private void OnDisable()
    {
        EnvironmentLoader.OnEnvironmentReady -= HandleEnvironmentReady;
    }

    private void Start()
    {
        if (spawnOnStartIfNoLoader && !hasSpawned && MenuSettings.Instance == null)
        {
            SpawnEnemyFromSettings();
        }
    }

    private void HandleEnvironmentReady()
    {
        if (!hasSpawned)
        {
            SpawnEnemyFromSettings();
        }
    }

    public void SpawnEnemyFromSettings()
    {
        if (hasSpawned) return;

        SandboxLevelSettings settings = MenuSettings.Instance != null
            ? MenuSettings.Instance.ActiveSettings
            : null;

        if (settings == null)
        {
            Debug.LogWarning("EnemySpawner: No active SandboxLevelSettings found on GameManager.");
            return;
        }

        if (!TryFindProfile(settings.weapon, settings.difficulty, out WeaponEnemyProfile profile) || profile.enemyPrefab == null)
        {
            Debug.LogWarning($"EnemySpawner: No valid enemyPrefab configured for weapon {settings.weapon} and difficulty {settings.difficulty}.");
            return;
        }

        Transform targetSpawn = spawnPoint != null ? spawnPoint : transform;
        GameObject spawnedEnemy = Instantiate(profile.enemyPrefab, targetSpawn.position, targetSpawn.rotation);

        Scene targetScene = SceneManager.GetSceneByName("FightScene");
        SceneManager.MoveGameObjectToScene(spawnedEnemy, targetScene);

        hasSpawned = true;

        EnemyAttackController attackController = spawnedEnemy.GetComponent<EnemyAttackController>();
        if (attackController != null)
        {
            attackController.Initialize(profile.enemySettings, settings.difficulty);
        }
    }

    private bool TryFindProfile(Weapon weapon, Difficulty difficulty, out WeaponEnemyProfile matchedProfile)
    {
        if (enemyProfiles != null)
        {
            // 1. Exact match on both Weapon and Difficulty
            for (int i = 0; i < enemyProfiles.Length; i++)
            {
                if (enemyProfiles[i].weaponType == weapon && enemyProfiles[i].difficulty == difficulty)
                {
                    matchedProfile = enemyProfiles[i];
                    return true;
                }
            }

            // 2. Optional fallback: match Weapon only if a specific Difficulty entry wasn't set up yet
            for (int i = 0; i < enemyProfiles.Length; i++)
            {
                if (enemyProfiles[i].weaponType == weapon)
                {
                    matchedProfile = enemyProfiles[i];
                    return true;
                }
            }
        }

        matchedProfile = default;
        return false;
    }
}

[Serializable]
public struct WeaponEnemyProfile
{
    public Weapon weaponType;
    public Difficulty difficulty;
    public GameObject enemyPrefab;
    public EnemySettings enemySettings;
}