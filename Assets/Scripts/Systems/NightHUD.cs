using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class NightHUD : MonoBehaviour
{
    public static NightHUD I;

    public TMP_Text clockText, scoreText, phaseText, taskText, subtitleText;
    public TMP_Text hpLabel, batteryLabel, staminaLabel, p3kText, spareText;
    public RectTransform hpFill, batteryFill, staminaFill;
    public GameObject subtitleBox;

    [Header("Penanda tugas")]
    public bool showMarkers = true;

    bool expanded;
    float subtitleUntil;

    // prompt interaksi
    static bool pOn;
    static string pText;
    static float pProg;
    GameObject promptBox;
    TMP_Text promptText;
    RectTransform promptFill;

    // penanda
    class Marker { public RectTransform rt; public Image bg; public TMP_Text txt; }
    readonly List<Marker> markers = new List<Marker>();
    readonly HashSet<Transform> seen = new HashSet<Transform>();
    Camera cam;
    ServiceCounter counter;

    void Awake()
    {
        I = this;
        BuildPrompt();
    }

    void Start()
    {
        ShiftStats.Reset();
        TaskBoard.Clear();
        PlayerVitals.Reset();
        subtitleBox.SetActive(false);
        counter = FindFirstObjectByType<ServiceCounter>();
        Say("Shift dimulai (Mode " + GameSession.Mode + ").", 4f);
    }

    public static void Say(string msg, float seconds = 3f)
    {
        if (I == null || I.subtitleBox == null) return;
        I.subtitleText.text = msg;
        I.subtitleBox.SetActive(true);
        I.subtitleUntil = Time.unscaledTime + seconds;
    }

    // dipanggil tiap frame oleh script interaksi selama prompt perlu tampil
    public static void Prompt(string text, float progress01)
    {
        pOn = true;
        pText = text;
        pProg = Mathf.Clamp01(progress01);
    }

    void Update()
    {
        var clk = ShiftClock.I;
        if (clk != null)
        {
            clockText.text = clk.TimeText;
            clockText.color = clk.IsFinal ? new Color(1f, 0.25f, 0.25f) : Color.white;
            phaseText.text = "Fase: " + clk.Phase;
        }
        scoreText.text = "Skor " + ShiftStats.Score;

        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            expanded = !expanded;
        DrawTasks();

        SetBar(hpFill, hpLabel, "HP", PlayerVitals.Health);
        SetBar(batteryFill, batteryLabel, PlayerVitals.FlashlightOn ? "SENTER ON" : "SENTER", PlayerVitals.Battery);
        SetBar(staminaFill, staminaLabel, "STA", PlayerVitals.Stamina);
        p3kText.text = "[Q] P3K\n" + PlayerVitals.P3K;
        spareText.text = "[R] Baterai\n" + PlayerVitals.SpareBattery;

        if (subtitleBox.activeSelf && Time.unscaledTime > subtitleUntil)
            subtitleBox.SetActive(false);
    }

    void LateUpdate()
    {
        // prompt
        promptBox.SetActive(pOn);
        if (pOn)
        {
            promptText.text = pText;
            promptFill.anchorMax = new Vector2(pProg, 1f);
        }
        pOn = false;

        UpdateMarkers();
    }

    void SetBar(RectTransform fill, TMP_Text label, string name, float value)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(value / 100f), 1f);
        label.text = name + " " + Mathf.RoundToInt(value);
    }

    void DrawTasks()
    {
        var sb = new StringBuilder("<b>TUGAS SHIFT (Tab)</b>\n");
        int max = expanded ? 8 : 2;
        var list = TaskBoard.Tasks;
        if (list.Count == 0) sb.Append("- tidak ada tugas -");
        for (int i = 0; i < list.Count && i < max; i++)
        {
            sb.Append("[ ] ").Append(list[i].title);
            if (list[i].remaining < 3600f)   // tugas fenomena (remaining 9999) tanpa timer
            {
                int s = Mathf.Max(0, Mathf.CeilToInt(list[i].remaining));
                string t = (s / 60) + ":" + (s % 60).ToString("00");
                if (s <= 15) t = "<color=#ff5555>" + t + "</color>";
                sb.Append("   ").Append(t);
            }
            sb.Append("\n");
        }
        if (list.Count > max) sb.Append("... +" + (list.Count - max) + " lagi");
        taskText.text = sb.ToString();
    }

    // ---------- Prompt ----------
    void BuildPrompt()
    {
        promptBox = new GameObject("Prompt", typeof(RectTransform), typeof(Image));
        promptBox.transform.SetParent(transform, false);
        var rt = promptBox.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 80f);
        rt.sizeDelta = new Vector2(440f, 66f);
        var bg = promptBox.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.8f);
        bg.raycastTarget = false;

        var tgo = new GameObject("Teks", typeof(RectTransform), typeof(TextMeshProUGUI));
        tgo.transform.SetParent(promptBox.transform, false);
        var trt = tgo.GetComponent<RectTransform>();
        trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -6f);
        trt.sizeDelta = new Vector2(420f, 30f);
        promptText = tgo.GetComponent<TextMeshProUGUI>();
        promptText.fontSize = 22;
        promptText.alignment = TextAlignmentOptions.Center;
        promptText.color = new Color(1f, 0.85f, 0.2f);
        promptText.raycastTarget = false;

        var barBg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
        barBg.transform.SetParent(promptBox.transform, false);
        var brt = barBg.GetComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = new Vector2(0f, 10f);
        brt.sizeDelta = new Vector2(400f, 12f);
        var bbg = barBg.GetComponent<Image>();
        bbg.color = new Color(0.25f, 0.25f, 0.25f, 1f);
        bbg.raycastTarget = false;

        var fgo = new GameObject("Isi", typeof(RectTransform), typeof(Image));
        fgo.transform.SetParent(barBg.transform, false);
        promptFill = fgo.GetComponent<RectTransform>();
        promptFill.anchorMin = Vector2.zero;
        promptFill.anchorMax = new Vector2(0f, 1f);
        promptFill.offsetMin = new Vector2(2f, 2f);
        promptFill.offsetMax = new Vector2(-2f, -2f);
        var fimg = fgo.GetComponent<Image>();
        fimg.color = new Color(1f, 0.85f, 0.2f);
        fimg.raycastTarget = false;

        promptBox.SetActive(false);
    }

    // ---------- Penanda tugas ----------
    Marker GetMarker(int i)
    {
        while (markers.Count <= i)
        {
            var go = new GameObject("Marker", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling();
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(30f, 30f);
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.8f);
            bg.raycastTarget = false;

            var tgo = new GameObject("T", typeof(RectTransform), typeof(TextMeshProUGUI));
            tgo.transform.SetParent(go.transform, false);
            var trt = tgo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var tx = tgo.GetComponent<TextMeshProUGUI>();
            tx.text = "!";
            tx.fontSize = 24;
            tx.fontStyle = FontStyles.Bold;
            tx.alignment = TextAlignmentOptions.Center;
            tx.raycastTarget = false;

            markers.Add(new Marker { rt = rt, bg = bg, txt = tx });
        }
        return markers[i];
    }

    static float MarkerOffsetY(Transform tg)
    {
        // objek besar (stok, chiller): tanda di lantai depan objek
        if (tg.GetComponentInChildren<SpriteRenderer>() != null) return -0.7f;
        // titik kosong (titik rak, titik layanan kasir): tepat di titiknya
        return 0f;
    }

    void UpdateMarkers()
    {
        int used = 0;
        if (showMarkers)
        {
            if (cam == null) cam = Camera.main;
            seen.Clear();
            if (cam != null)
            {
                foreach (var t in TaskBoard.Tasks)
                {
                    Transform tg = null;
                    if (t.stageTargets != null && t.stage < t.stageTargets.Length)
                        tg = t.stageTargets[t.stage];
                    else if (t.kind == "customer" && counter != null && CustomerAI.Queue.Count > 0)
                        tg = counter.servicePoint;

                    if (tg == null || !seen.Add(tg)) continue;

                    // kalau objek punya anak bernama "Tanda", pakai posisinya
                    Transform custom = tg.Find("Tanda");
                    Vector3 wp = custom != null ? custom.position
                                                : tg.position + Vector3.up * MarkerOffsetY(tg);
                    Vector3 sp = cam.WorldToScreenPoint(wp);
                    if (sp.z <= 0f || sp.x < 0f || sp.x > Screen.width || sp.y < 0f || sp.y > Screen.height)
                        continue;

                    var m = GetMarker(used++);
                    m.rt.gameObject.SetActive(true);
                    m.rt.position = new Vector3(sp.x, sp.y, 0f);
                    m.rt.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.12f);
                    bool urgent = t.remaining <= 15f;
                    m.txt.color = urgent ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.85f, 0.2f);
                }
            }
        }
        for (int i = used; i < markers.Count; i++) markers[i].rt.gameObject.SetActive(false);
    }

    [ContextMenu("Tes: tambah tugas")]
    void TesTugas()
    {
        TaskBoard.Add("Layani customer", 40f);
        TaskBoard.Add("Ambil stok di gudang", 155f);
        TaskBoard.Add("Cek suhu chiller", 155f);
    }

    [ContextMenu("Tes: HP turun")]
    void TesHP() { PlayerVitals.Health = Mathf.Max(0f, PlayerVitals.Health - 25f); }

    [ContextMenu("Tes: skor +100")]
    void TesSkor() { TaskBoard.Reward(100); }
}