using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Layar hasil shift: Victory (jam 06.00, HP > 0) dan Defeat (HP 0).
// Muncul otomatis di scene yang punya ShiftClock. Tidak perlu dipasang manual.
public class ShiftResult : MonoBehaviour
{
    public static bool Ended;

    [Header("Tes cepat (hanya saat Play)")]
    public bool forceDefeat;   // centang untuk mencoba layar Defeat

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (ShiftClock.I == null) return;
        if (FindFirstObjectByType<ShiftResult>() != null) return;
        new GameObject("ShiftResult").AddComponent<ShiftResult>();
    }

    void Awake()
    {
        Ended = false;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Time.timeScale == 0f) Time.timeScale = 1f;
    }

    void Update()
    {
        if (!Ended)
        {
            var clock = ShiftClock.I;
            if (clock == null) return;

#if UNITY_EDITOR
            if (forceDefeat) PlayerVitals.Health = 0f;
            if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
                PlayerVitals.Health = 0f;   // tes Defeat: tekan K saat Play
#endif
            if (PlayerVitals.Health <= 0f) Show(false);
            else if (clock.Finished) Show(true);
            return;
        }

        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.rKey.wasPressedThisFrame) Retry();
        else if (kb.lKey.wasPressedThisFrame) GoLevelSelect();
        else if (kb.mKey.wasPressedThisFrame) GoMenu();
    }

    // ---------- Logika hasil ----------

    string CalcRating()
    {
        float total = ShiftStats.Served + ShiftStats.Missed;
        float taskRatio = total > 0f ? ShiftStats.Served / total : 0f;
        float phenRatio = ShiftStats.PhenomenaTotal > 0
            ? (float)ShiftStats.PhenomenaChecked / ShiftStats.PhenomenaTotal : 1f;
        float hpRatio = Mathf.Clamp01(PlayerVitals.Health / 100f);

        bool surv = GameSession.Mode == "Survival";
        float s = surv
            ? 0.30f * taskRatio + 0.30f * phenRatio + 0.40f * hpRatio   // GDD Survival
            : 0.70f * taskRatio + 0.15f * phenRatio + 0.15f * hpRatio;  // GDD Ekonomi

        if (s >= 0.85f) return "S";
        if (s >= 0.70f) return "A";
        if (s >= 0.50f) return "B";
        return "C";
    }

    void Show(bool victory)
    {
        Ended = true;
        var clock = ShiftClock.I;
        string timeText = clock != null ? clock.TimeText : "--.--";
        if (clock != null) clock.Finished = true;

        string rating = victory ? CalcRating() : "";
        string unlockMsg = "";

        if (victory)
        {
            int unlocked = PlayerPrefs.GetInt("UnlockedLevel", 1);
            int target = Mathf.Min(3, GameSession.Level + 1);
            // GDD: Level 3 butuh Level 2 dengan rating minimal C (C = nilai terendah, jadi selalu lolos)
            if (GameSession.Level < 3 && target > unlocked)
            {
                PlayerPrefs.SetInt("UnlockedLevel", target);
                PlayerPrefs.Save();
                unlockMsg = "LEVEL " + target + " TERBUKA!";
            }
        }

        Time.timeScale = 0f;
        Build(victory, rating, timeText, unlockMsg);
    }

    // ---------- Tombol ----------

    void Retry()
    {
        Time.timeScale = 1f;
        Ended = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    void GoLevelSelect()
    {
        Time.timeScale = 1f;
        Ended = false;
        SceneManager.LoadScene("LevelSelect");
    }
    void GoMenu()
    {
        Time.timeScale = 1f;
        Ended = false;
        SceneManager.LoadScene("MainMenu");
    }

    // ---------- Membangun UI lewat kode ----------

    void Build(bool victory, string rating, string timeText, string unlockMsg)
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        var canvasGo = new GameObject("ResultCanvas", typeof(RectTransform), typeof(Canvas),
                                      typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Latar gelap
        var dim = MakeImage(canvasGo.transform, new Color(0f, 0f, 0f, 0.85f), Vector2.zero, Vector2.zero);
        var dimRt = dim.rectTransform;
        dimRt.anchorMin = Vector2.zero; dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero; dimRt.offsetMax = Vector2.zero;

        // Kotak utama
        var box = MakeImage(canvasGo.transform, new Color(0.07f, 0.07f, 0.10f, 0.98f),
                            Vector2.zero, new Vector2(1000, 720));

        Color gold = new Color(0.96f, 0.62f, 0.07f);
        Color red = new Color(0.9f, 0.2f, 0.2f);
        Color white = new Color(0.92f, 0.92f, 0.95f);
        Color grey = new Color(0.6f, 0.6f, 0.7f);

        MakeText(box.transform, victory ? "SHIFT SELESAI" : "KAMU GAGAL BERTAHAN",
                 64, victory ? gold : red, TextAlignmentOptions.Center,
                 new Vector2(0, 290), new Vector2(900, 90), FontStyles.Bold);

        string sub = victory ? "06.00  -  Kamu bertahan sampai pagi" : "Jam terakhir  " + timeText;
        MakeText(box.transform, sub, 28, white, TextAlignmentOptions.Center,
                 new Vector2(0, 225), new Vector2(900, 50), FontStyles.Normal);

        MakeText(box.transform, "LEVEL " + GameSession.Level + "   |   MODE " + GameSession.Mode.ToUpper(),
                 22, grey, TextAlignmentOptions.Center,
                 new Vector2(0, 185), new Vector2(900, 40), FontStyles.Normal);

        // Rekap
        string pos = "<pos=62%>";
        string stats = "Skor" + pos + ShiftStats.Score + "\n"
                     + "Task selesai" + pos + ShiftStats.Served + "\n"
                     + "Task terlambat" + pos + ShiftStats.Missed + "\n";
        if (victory)
        {
            stats += "Fenomena diperiksa" + pos + ShiftStats.PhenomenaChecked + " / " + ShiftStats.PhenomenaTotal + "\n"
                   + "HP tersisa" + pos + Mathf.RoundToInt(PlayerVitals.Health) + "%";
        }

        float statsX = victory ? -150f : 0f;
        float statsW = victory ? 560f : 640f;
        MakeText(box.transform, stats, 34, white, TextAlignmentOptions.TopLeft,
                 new Vector2(statsX, 20), new Vector2(statsW, 300), FontStyles.Normal);

        if (victory)
        {
            MakeText(box.transform, "RATING", 26, grey, TextAlignmentOptions.Center,
                     new Vector2(330, 150), new Vector2(300, 40), FontStyles.Normal);
            MakeText(box.transform, rating, 180, RatingColor(rating), TextAlignmentOptions.Center,
                     new Vector2(330, 50), new Vector2(300, 220), FontStyles.Bold);
        }

        if (!string.IsNullOrEmpty(unlockMsg))
            MakeText(box.transform, unlockMsg, 32, gold, TextAlignmentOptions.Center,
                     new Vector2(0, -170), new Vector2(900, 50), FontStyles.Bold);

        // Tombol
        MakeButton(box.transform, "ULANGI  (R)", new Vector2(-310, -255), Retry);
        MakeButton(box.transform, "PILIH LEVEL  (L)", new Vector2(0, -255), GoLevelSelect);
        MakeButton(box.transform, "MENU UTAMA  (M)", new Vector2(310, -255), GoMenu);
    }

    static Color RatingColor(string r)
    {
        switch (r)
        {
            case "S": return new Color(1f, 0.82f, 0.2f);
            case "A": return new Color(0.4f, 0.9f, 0.5f);
            case "B": return new Color(0.5f, 0.75f, 1f);
            default: return new Color(0.7f, 0.7f, 0.75f);
        }
    }

    static Image MakeImage(Transform parent, Color color, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Img", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    static TextMeshProUGUI MakeText(Transform parent, string text, float size, Color color,
                                    TextAlignmentOptions align, Vector2 pos, Vector2 boxSize, FontStyles style)
    {
        var go = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        return t;
    }

    static void MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        var size = new Vector2(280, 70);
        var img = MakeImage(parent, new Color(0.96f, 0.62f, 0.07f), pos, size);
        img.gameObject.name = "Btn " + label;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(action);

        var colors = btn.colors;
        colors.highlightedColor = new Color(1f, 0.8f, 0.4f);
        colors.pressedColor = new Color(0.8f, 0.5f, 0.05f);
        btn.colors = colors;

        MakeText(img.transform, label, 24, new Color(0.08f, 0.08f, 0.1f),
                 TextAlignmentOptions.Center, Vector2.zero, size, FontStyles.Bold);
    }
}