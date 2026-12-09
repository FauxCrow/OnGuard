using TMPro;
using UnityEditor;
using UnityEngine;

public class LoadTicketingScreen : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI m_TextMeshPro;
    [SerializeField] private MenuSettings menu;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        menu = GameObject.FindWithTag("GameManager").GetComponent<MenuSettings>();
        menu.SetScreen(m_TextMeshPro);
    }

    public void UpdateMenuDifficulty()
    {
        menu.ChangeDifficulty();
    }

    public void UpdateMenuWeapon()
    {
        menu.ToggleWeapon();
    }

    public void UpdateMenuLevel(int levelIndex)
    {
        menu.ChangeLevel(levelIndex);
    }
}
