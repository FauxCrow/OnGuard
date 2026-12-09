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
        if (VRFader.Instance != null)
        {
            yield return VRFader.Instance.StartCoroutine(VRFader.Instance.Fade(1f, 1f));
        }

        yield return new WaitForSeconds(7f);

        AsyncOperation fightLoad = SceneManager.LoadSceneAsync(fightSceneName, LoadSceneMode.Single);
        while (fightLoad != null && !fightLoad.isDone)
        {
            yield return null;
        }

        VRFader.Instance?.RefreshMainCamera();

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
        yield return null;

        if (VRFader.Instance != null)
        {
            yield return VRFader.Instance.StartCoroutine(VRFader.Instance.Fade(0f, 1f));
        }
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

    public void LoadMainMenuScene()
    {
        StartCoroutine(LoadMenu());
    }

    private IEnumerator LoadMenu()
    {
        AsyncOperation menuLoad = SceneManager.LoadSceneAsync("MainMenu");
        while (menuLoad != null && !menuLoad.isDone)
        {
            yield return null;
        }

        VRFader.Instance?.RefreshMainCamera();
    }
}