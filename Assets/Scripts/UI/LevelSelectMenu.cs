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

    [Header("Buka semua level")]
    public bool bukaSemuaLevel = true;          // true = semua level bisa dipilih (untuk build ini)
    public bool unlockAllForTesting = false;    // dipertahankan agar pengaturan lama tidak hilang

    [Header("Teks tombol")]
    public string teksTombol = "MULAI SHIFT";
    public string teksTerkunci = "TERKUNCI";

    [Header("Warna tombol")]
    public Color warnaTombolTerbuka = new Color(0.97f, 0.58f, 0.07f, 1f);   // oranye seperti Mulai Shift
    public Color warnaTeksTerbuka   = new Color(0.12f, 0.12f, 0.16f, 1f);   // teks gelap
    public Color warnaTombolTerkunci = new Color(0.30f, 0.30f, 0.34f, 1f);
    public Color warnaTeksTerkunci   = new Color(0.65f, 0.65f, 0.70f, 1f);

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
        if (bukaSemuaLevel || unlockAllForTesting) unlocked = 3;

        SetLock(level2Button, level2Label, unlocked >= 2);
        SetLock(level3Button, level3Label, unlocked >= 3);
    }

    void SetLock(Button b, TextMeshProUGUI label, bool open)
    {
        if (b != null)
        {
            b.interactable = open;
            if (b.targetGraphic != null)
                b.targetGraphic.color = open ? warnaTombolTerbuka : warnaTombolTerkunci;
        }
        if (label != null)
        {
            label.text = open ? teksTombol : teksTerkunci;
            label.color = open ? warnaTeksTerbuka : warnaTeksTerkunci;
        }
    }

    [ContextMenu("Terapkan tampilan terbuka (Editor)")]
    void TerapkanTampilanEditor()
    {
        SetLock(level2Button, level2Label, true);
        SetLock(level3Button, level3Label, true);
#if UNITY_EDITOR
        if (level2Button != null && level2Button.targetGraphic != null) UnityEditor.EditorUtility.SetDirty(level2Button.targetGraphic);
        if (level3Button != null && level3Button.targetGraphic != null) UnityEditor.EditorUtility.SetDirty(level3Button.targetGraphic);
        if (level2Label != null) UnityEditor.EditorUtility.SetDirty(level2Label);
        if (level3Label != null) UnityEditor.EditorUtility.SetDirty(level3Label);
#endif
    }

    public void PlayLevel(int level)
    {
        GameSession.Level = level;
        string scene = "Level" + level + "_" + GameSession.Mode;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogWarning("Scene " + scene + " belum ada.");
            if (modeLabel != null)
                modeLabel.text = "Level " + level + " belum tersedia di mode " + GameSession.Mode;
            return;   // tidak terjadi apa-apa, tidak error
        }
        SceneManager.LoadScene(scene);
    }

    public void Back()
    {
        SceneManager.LoadScene("ModeSelect");
    }
}