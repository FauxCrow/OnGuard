using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnvironmentLoader : MonoBehaviour
{
    public static event Action OnEnvironmentReady;

    public void LoadFightAndEnvironment(string fightSceneName, Level level)
    {
        StartCoroutine(LoadFightAndEnvironmentRoutine(fightSceneName, level));
    }

    private IEnumerator LoadFightAndEnvironmentRoutine(string fightSceneName, Level level)
    {
        AsyncOperation fightLoad = SceneManager.LoadSceneAsync(fightSceneName, LoadSceneMode.Single);
        while (fightLoad != null && !fightLoad.isDone)
        {
            yield return null;
        }

        string envSceneName = GetSceneNameForLevel(level);
        if (!string.IsNullOrEmpty(envSceneName))
        {
            AsyncOperation envLoad = SceneManager.LoadSceneAsync(envSceneName, LoadSceneMode.Additive);
            while (envLoad != null && !envLoad.isDone)
            {
                yield return null;
            }
        }

        yield return null;

        Scene targetScene = SceneManager.GetSceneByName(envSceneName);
        SceneManager.SetActiveScene(targetScene);

        OnEnvironmentReady?.Invoke();
    }

    private string GetSceneNameForLevel(Level level)
    {
        return level switch
        {
            Level.ALLEY => "Alley",
            Level.VOIDDECK => "Void Deck",
            _ => null
        };
    }

    public void LoadEnvironmentByType(Level level)
    {
        StartCoroutine(LoadAdditiveOnlyRoutine(level));
    }

    private IEnumerator LoadAdditiveOnlyRoutine(Level level)
    {
        string envSceneName = GetSceneNameForLevel(level);
        if (!string.IsNullOrEmpty(envSceneName))
        {
            AsyncOperation envLoad = SceneManager.LoadSceneAsync(envSceneName, LoadSceneMode.Additive);
            while (envLoad != null && !envLoad.isDone)
            {
                yield return null;
            }
        }

        yield return null;
        OnEnvironmentReady?.Invoke();
    }

    public void LoadSceneByName(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
}