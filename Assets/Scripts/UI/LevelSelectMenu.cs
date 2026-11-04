using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelSelectMenu : MonoBehaviour
{
    public TextMeshProUGUI modeLabel;
    public Button level2Button;
    public Button level3Button;
    public TextMeshProUGUI level2Label;
    public TextMeshProUGUI level3Label;
    public bool unlockAllForTesting = false;

    void Start()
    {
        if (modeLabel != null)
            modeLabel.text = "MODE: " + GameSession.Mode.ToUpper();

        int unlocked = PlayerPrefs.GetInt("UnlockedLevel", 1);
        if (unlockAllForTesting) unlocked = 3;

        SetLock(level2Button, level2Label, "LEVEL 2", unlocked >= 2);
        SetLock(level3Button, level3Label, "LEVEL 3", unlocked >= 3);
    }

    void SetLock(Button b, TextMeshProUGUI label, string name, bool open)
    {
        if (b != null) b.interactable = open;
        if (label != null) label.text = open ? name : name + "  (TERKUNCI)";
    }

    public void PlayLevel(int level)
    {
        GameSession.Level = level;
        SceneManager.LoadScene("Level" + level + "_" + GameSession.Mode);
    }

    public void Back()
    {
        SceneManager.LoadScene("ModeSelect");
    }
}