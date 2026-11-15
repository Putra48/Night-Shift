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

    [Header("Deskripsi per level (objek Desc di tiap kartu)")]
    public TextMeshProUGUI desc1;
    public TextMeshProUGUI desc2;
    public TextMeshProUGUI desc3;

    public bool unlockAllForTesting = false;

    void Start()
    {
        bool survival = GameSession.Mode == "Survival";

        if (modeLabel != null)
            modeLabel.text = "MODE: " + GameSession.Mode.ToUpper();

        if (desc1 != null) desc1.text = survival
            ? "Tutorial horor. Pelajari task, senter, fenomena, dan cara bersembunyi. Entity baru muncul jam 00.00 dan belum bisa memburu."
            : "Tutorial santai. Pelajari task, senter, dan arti fenomena tanpa tekanan berlebihan.";

        if (desc2 != null) desc2.text = survival
            ? "Pengalaman horor penuh. Semua mekanik aktif, entity bisa Stalk dan Hunt mulai fase Dangerous. Setiap langkah berisiko."
            : "Pengalaman kerja penuh. Semua tipe task aktif, optimalkan rute dan waktu. Customer datang sampai fase Final.";

        if (desc3 != null) desc3.text = survival
            ? "Tantangan ekstrem. Entity aktif sejak 22.00, tidak ada fase aman. Bertahan di map besar tanpa banyak sumber daya."
            : "Tantangan manajemen. Map besar dengan area luar dan ruang bawah tanah, banyak task, dua panel breaker.";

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
        string scene = "Level" + level + "_" + GameSession.Mode;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogWarning("Scene " + scene + " belum ada, pakai versi Ekonomi.");
            scene = "Level" + level + "_Ekonomi";
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning("Level " + level + " belum dibuat.");
                return;   // tidak terjadi apa-apa, tidak error
            }
        }
        SceneManager.LoadScene(scene);
    }

    public void Back()
    {
        SceneManager.LoadScene("ModeSelect");
    }
}