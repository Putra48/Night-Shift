using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Game manager Level 1 (Mode Ekonomi): jam shift 22:00 -> 06:00, tugas acak (kasir / stok / chiller),
// tahan E untuk mengerjakan, skor, rating, HUD, dan layar hasil. HUD dibuat otomatis lewat kode.
public class Level1Game : MonoBehaviour
{
    [System.Serializable]
    public class TaskType
    {
        public string name;       // nama tugas
        public string verb;       // teks prompt
        public Vector2 point;     // posisi interaksi (feet pemain)
        public float holdTime;    // detik tahan E
        public float deadline;    // detik batas waktu
    }

    class ActiveTask
    {
        public TaskType type;
        public float timeLeft;
        public GameObject marker;
    }

    [Header("Shift")]
    public float shiftDuration = 300f;          // detik nyata untuk 22:00 -> 06:00
    public float firstTaskDelay = 4f;
    public Vector2 taskInterval = new Vector2(20f, 35f);
    public int maxActiveTasks = 3;
    public float interactRadius = 1.8f;

    [Header("Skor & Rating (Mode Ekonomi)")]
    public int scorePerTask = 10;
    public float ratingStart = 5f;
    public float ratingPenalty = 0.5f;
    public float failBelowRating = 1f;

    [Header("Tugas")]
    public TaskType[] taskTypes =
    {
        new TaskType { name = "Layani pelanggan", verb = "Layani pelanggan", point = new Vector2(23.5f, 4.6f), holdTime = 2f, deadline = 60f },
        new TaskType { name = "Isi stok rak",     verb = "Isi stok",         point = new Vector2(8.6f, 13.8f), holdTime = 3f, deadline = 90f },
        new TaskType { name = "Cek chiller",      verb = "Cek chiller",      point = new Vector2(27f, 6.5f),   holdTime = 2f, deadline = 75f },
    };

    [Header("Opsional")]
    public TMP_FontAsset font;

    Transform player;
    PlayerController pc;
    GameObject customer;

    readonly List<ActiveTask> tasks = new List<ActiveTask>();
    float elapsed, nextSpawn, holdProgress, rating;
    int score, served, missed;
    bool ended;
    Sprite markerSprite;

    // HUD
    TextMeshProUGUI clockText, scoreText, ratingText, taskListText, promptText, resultTitle, resultBody;
    RectTransform barFill;
    GameObject barRoot, resultPanel;

    void Start()
    {
        Time.timeScale = 1f;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) { Debug.LogError("Objek Player (tag Player) tidak ditemukan. Jalankan Night Shift > Build Level 1."); enabled = false; return; }
        player = p.transform;
        pc = p.GetComponent<PlayerController>();
        customer = GameObject.Find("Customer");
        if (customer != null) customer.SetActive(false);

        rating = ratingStart;
        nextSpawn = firstTaskDelay;

        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        markerSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

        BuildHud();
        UpdateHud();
    }

    void Update()
    {
        if (ended) return;

        elapsed += Time.deltaTime;

        // ---- spawn tugas ----
        if (elapsed >= nextSpawn)
        {
            SpawnTask();
            nextSpawn = elapsed + Random.Range(taskInterval.x, taskInterval.y);
        }

        // ---- deadline tugas ----
        for (int i = tasks.Count - 1; i >= 0; i--)
        {
            tasks[i].timeLeft -= Time.deltaTime;
            if (tasks[i].timeLeft <= 0f)
            {
                missed++;
                rating = Mathf.Max(0f, rating - ratingPenalty);
                RemoveTask(tasks[i]);
            }
        }

        // ---- interaksi tahan E ----
        ActiveTask near = null;
        float best = interactRadius;
        foreach (var t in tasks)
        {
            float d = Vector2.Distance(player.position, t.type.point);
            if (d <= best) { best = d; near = t; }
        }

        var kb = Keyboard.current;
        bool holding = kb != null && kb.eKey.isPressed;

        if (near != null && holding)
        {
            holdProgress += Time.deltaTime;
            pc.InputLocked = true;
            if (holdProgress >= near.type.holdTime)
            {
                score += scorePerTask;
                served++;
                RemoveTask(near);
                holdProgress = 0f;
                pc.InputLocked = false;
            }
        }
        else
        {
            holdProgress = 0f;
            pc.InputLocked = false;
        }

        // ---- marker bergerak naik-turun ----
        foreach (var t in tasks)
            if (t.marker != null)
                t.marker.transform.position = new Vector3(t.type.point.x, t.type.point.y + 1.4f + Mathf.Sin(Time.time * 4f) * 0.12f, 0f);

        // ---- prompt ----
        if (near != null)
        {
            promptText.text = "Tahan [E]  " + near.type.verb;
            promptText.gameObject.SetActive(true);
            barRoot.SetActive(true);
            barFill.anchorMax = new Vector2(Mathf.Clamp01(holdProgress / near.type.holdTime), 1f);
        }
        else
        {
            promptText.gameObject.SetActive(false);
            barRoot.SetActive(false);
        }

        UpdateHud();

        // ---- akhir shift ----
        if (rating <= failBelowRating) EndShift(false);
        else if (elapsed >= shiftDuration) EndShift(true);
    }

    void SpawnTask()
    {
        if (tasks.Count >= maxActiveTasks) return;

        // pilih tipe yang belum aktif
        var free = new List<TaskType>();
        foreach (var tt in taskTypes)
        {
            bool used = false;
            foreach (var a in tasks) if (a.type == tt) used = true;
            if (!used) free.Add(tt);
        }
        if (free.Count == 0) return;

        var type = free[Random.Range(0, free.Count)];
        var at = new ActiveTask { type = type, timeLeft = type.deadline };

        var m = new GameObject("Marker_" + type.name);
        var sr = m.AddComponent<SpriteRenderer>();
        sr.sprite = markerSprite;
        sr.color = new Color(1f, 0.82f, 0.2f, 1f);
        sr.sortingOrder = 5000;
        m.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
        m.transform.rotation = Quaternion.Euler(0, 0, 45f);
        at.marker = m;

        tasks.Add(at);
        if (type == taskTypes[0] && customer != null) customer.SetActive(true);
    }

    void RemoveTask(ActiveTask t)
    {
        if (t.marker != null) Destroy(t.marker);
        if (t.type == taskTypes[0] && customer != null) customer.SetActive(false);
        tasks.Remove(t);
    }

    // ------------------------------------------------------------------ HUD

    void UpdateHud()
    {
        float hours = 22f + (elapsed / shiftDuration) * 8f;
        int h = Mathf.FloorToInt(hours) % 24;
        int m = Mathf.FloorToInt((hours - Mathf.Floor(hours)) * 60f);
        clockText.text = h.ToString("00") + ":" + m.ToString("00");
        scoreText.text = "SKOR  " + score;
        ratingText.text = "RATING  " + rating.ToString("0.0") + " / 5";

        var sb = new System.Text.StringBuilder("TUGAS AKTIF\n");
        if (tasks.Count == 0) sb.Append("- (tidak ada)");
        foreach (var t in tasks)
            sb.Append("- " + t.type.name + "  (" + Mathf.CeilToInt(t.timeLeft) + "s)\n");
        taskListText.text = sb.ToString();
    }

    void BuildHud()
    {
        var canvasGo = new GameObject("HUD");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        var tr = canvasGo.transform;
        var dark = new Color(0.07f, 0.08f, 0.11f, 0.82f);
        var orange = new Color(1f, 0.62f, 0.2f, 1f);

        // kiri atas: jam
        MakePanel("PanelJam", tr, new Vector2(0, 1), new Vector2(30, -30), new Vector2(300, 110), dark);
        clockText = MakeText("Jam", tr, "22:00", 64, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(50, -36), new Vector2(260, 70), orange);
        MakeText("Info", tr, "Shift Pertama - Ekonomi", 22, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(50, -100), new Vector2(270, 30), Color.white);

        // kiri bawah: daftar tugas
        MakePanel("PanelTugas", tr, new Vector2(0, 1), new Vector2(30, -160), new Vector2(430, 200), dark);
        taskListText = MakeText("Tugas", tr, "", 24, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(48, -172), new Vector2(400, 180), Color.white);

        // kanan atas: skor & rating
        MakePanel("PanelSkor", tr, new Vector2(1, 1), new Vector2(-30, -30), new Vector2(380, 110), dark);
        scoreText = MakeText("Skor", tr, "SKOR 0", 36, TextAlignmentOptions.Right, new Vector2(1, 1), new Vector2(-50, -38), new Vector2(340, 45), orange);
        ratingText = MakeText("Rating", tr, "", 28, TextAlignmentOptions.Right, new Vector2(1, 1), new Vector2(-50, -86), new Vector2(340, 36), Color.white);

        // bawah tengah: prompt + progress bar
        promptText = MakeText("Prompt", tr, "", 32, TextAlignmentOptions.Center, new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(700, 50), Color.white);
        barRoot = MakePanel("BarBg", tr, new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(420, 22), new Color(0f, 0f, 0f, 0.7f)).gameObject;
        var fill = MakePanel("BarFill", barRoot.transform, new Vector2(0, 0), Vector2.zero, Vector2.zero, orange);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1);
        fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
        barFill = fill;
        barRoot.SetActive(false);
        promptText.gameObject.SetActive(false);

        // kontrol (bawah kiri)
        MakeText("Kontrol", tr, "WASD gerak   Shift lari   E tahan = kerjakan tugas", 20, TextAlignmentOptions.Left, new Vector2(0, 0), new Vector2(30, 20), new Vector2(800, 30), new Color(1, 1, 1, 0.6f));

        // layar hasil
        var panel = MakePanel("ResultPanel", tr, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 620), new Color(0.05f, 0.06f, 0.09f, 0.96f));
        resultPanel = panel.gameObject;
        resultTitle = MakeText("ResTitle", panel, "SHIFT SELESAI", 56, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(800, 80), orange);
        resultBody = MakeText("ResBody", panel, "", 32, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(800, 280), Color.white);
        MakeButton("BtnUlang", panel, "MAIN LAGI", new Vector2(-250, -540), orange, () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        MakeButton("BtnLevel", panel, "PILIH LEVEL", new Vector2(0, -540), orange, () => SceneManager.LoadScene("LevelSelect"));
        MakeButton("BtnMenu", panel, "MENU UTAMA", new Vector2(250, -540), orange, () => SceneManager.LoadScene("MainMenu"));
        resultPanel.SetActive(false);
    }

    RectTransform MakePanel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    TextMeshProUGUI MakeText(string name, Transform parent, string txt, int size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 sz, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sz;
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = txt;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    void MakeButton(string name, Transform parent, string label, Vector2 pos, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(220, 64);
        go.GetComponent<Image>().color = color;
        go.GetComponent<Button>().onClick.AddListener(onClick);
        var t = MakeText("Label", go.transform, label, 26, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 64), new Color(0.1f, 0.1f, 0.12f));
        t.raycastTarget = false;
    }

    void EndShift(bool win)
    {
        ended = true;
        pc.InputLocked = true;
        promptText.gameObject.SetActive(false);
        barRoot.SetActive(false);

        if (win && PlayerPrefs.GetInt("UnlockedLevel", 1) < 2)
        {
            PlayerPrefs.SetInt("UnlockedLevel", 2);
            PlayerPrefs.Save();
        }

        resultTitle.text = win ? "SHIFT SELESAI - 06:00" : "SHIFT GAGAL";
        resultTitle.color = win ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.4f, 0.4f);
        resultBody.text =
            (win ? "Kamu selamat sampai pagi." : "Rating toko terlalu rendah.") + "\n\n" +
            "Skor: " + score + "\n" +
            "Tugas selesai: " + served + "\n" +
            "Tugas terlewat: " + missed + "\n" +
            "Rating akhir: " + rating.ToString("0.0") + " / 5";
        resultPanel.SetActive(true);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        foreach (var t in taskTypes)
            Gizmos.DrawWireSphere(new Vector3(t.point.x, t.point.y, 0f), interactRadius);
    }
}
