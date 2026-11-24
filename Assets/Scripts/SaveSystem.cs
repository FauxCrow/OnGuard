using System.IO;
using UnityEngine;

// TODO: Edit to data we mean to save
[System.Serializable]
public class PlayerSaveData
{
    public int highScore;
    public float health;
    public string playerName;
}

public class SaveSystem : MonoBehaviour
{
    private string savePath;

    private void Awake()
    {
        savePath = Path.Combine(Application.persistentDataPath, "savefile.json");
    }

    public void SaveGame(PlayerSaveData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
    }

    public PlayerSaveData LoadGame()
    {
        if (!File.Exists(savePath)) return new PlayerSaveData();

        string json = File.ReadAllText(savePath);
        return JsonUtility.FromJson<PlayerSaveData>(json);
    }
}