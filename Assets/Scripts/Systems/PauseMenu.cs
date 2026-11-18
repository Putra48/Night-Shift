using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// GDD R20 / 3.6: Esc = pause, mini map statis di pause screen.
// Survival: dunia tetap berjalan 2 detik setelah pause (pemain terkunci), baru berhenti.
// Marker task hanya di Mode Ekonomi.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    public float survivalGrace = 2f;          // detik (GDD: waktu entity tetap berjalan 2 detik setelah pause)

    const int MapW = 640, MapH = 352;

    GameObject root, controlsPanel;
    RectTransform mapRect, playerDot;
    RawImage mapImg;
    TextMeshProUGUI infoText;
    Texture2D mapTex;
    readonly List<GameObject> labels = new List<GameObject>();

    float xMin, yMin, xMax, yMax, scale, offX, offY;
    bool graceRunning, prevLocked;
    float graceLeft;
    PlayerController pc;
    Transform player;

    void Awake()
    {
        IsPaused = false;
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.transform; pc = p.GetComponent<PlayerController>(); }
    }

    void OnDestroy()
    {
        if (IsPaused) Time.timeScale = 1f;
        IsPaused = false;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (ShiftResult.Ended)
        {
            if (IsPaused) Resume();
            return;
        }

        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (IsPaused)
            {
                if (controlsPanel != null && controlsPanel.activeSelf) controlsPanel.SetActive(false);
                else Resume();
            }
            else Open();
        }

        if (!IsPaused) return;

        if (graceRunning)
        {
            graceLeft -= Time.unscaledDeltaTime;
            if (graceLeft <= 0f) { graceRunning = false; Time.timeScale = 0f; }
        }

        UpdatePlayerDot();
        UpdateInfo();

        if (kb.mKey.wasPressedThisFrame) ToMenu();
    }

    // ================= Buka / tutup =================

    void Open()
    {
        if (player == null) return;
        BuildUI();
        RebuildMap();
        root.SetActive(true);
        controlsPanel.SetActive(false);
        IsPaused = true;

        prevLocked = pc != null && pc.InputLocked;
        if (pc != null) pc.InputLocked = true;

        if (GameSession.Mode == "Survival" && survivalGrace > 0f)
        {
            graceRunning = true;
            graceLeft = survivalGrace;
            Time.timeScale = 1f;
        }
        else
        {
            graceRunning = false;
            Time.timeScale = 0f;
        }
    }

    void Resume()
    {
        IsPaused = false;
        graceRunning = false;
        Time.timeScale = 1f;
        if (root != null) root.SetActive(false);
        if (pc != null) pc.InputLocked = prevLocked;
    }

    void ToMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    // ================= Info =================

    void UpdateInfo()
    {
        if (infoText == null) return;
        var clk = ShiftClock.I;
        string jam = clk != null ? clk.TimeText : "--.--";
        string phase = clk != null ? clk.Phase : "-";
        infoText.text = "JAM " + jam + "   |   FASE " + phase + "   |   MODE " + GameSession.Mode.ToUpper() +
                        "   |   LEVEL " + GameSession.Level + "   |   SKOR " + ShiftStats.Score;
    }

    void UpdatePlayerDot()
    {
        if (playerDot == null || player == null) return;
        playerDot.anchoredPosition = WorldToMap(player.position);
    }

    // ================= Mini map =================

    Vector2 WorldToMap(Vector2 w)
    {
        float px = (w.x - xMin) * scale + offX;
        float py = (w.y - yMin) * scale + offY;
        return new Vector2(px - MapW * 0.5f, py - MapH * 0.5f);
    }

    float PX(float wx) { return (wx - xMin) * scale + offX; }
    float PY(float wy) { return (wy - yMin) * scale + offY; }

    void RebuildMap()
    {
        foreach (var l in labels) if (l != null) Destroy(l);
        labels.Clear();

        // batas dunia dari semua zona lampu
        xMin = float.MaxValue; yMin = float.MaxValue; xMax = float.MinValue; yMax = float.MinValue;
        foreach (var z in LightZone.All)
        {
            Vector2 c = z.transform.position;
            xMin = Mathf.Min(xMin, c.x - z.size.x * 0.5f);
            xMax = Mathf.Max(xMax, c.x + z.size.x * 0.5f);
            yMin = Mathf.Min(yMin, c.y - z.size.y * 0.5f);
            yMax = Mathf.Max(yMax, c.y + z.size.y * 0.5f);
        }
        if (xMin > xMax) { xMin = 0f; yMin = 0f; xMax = 30f; yMax = 18f; }
        xMin -= 0.5f; yMin -= 0.5f; xMax += 0.5f; yMax += 0.5f;

        float w = xMax - xMin, h = yMax - yMin;
        scale = Mathf.Min(MapW / w, MapH / h);
        offX = (MapW - w * scale) * 0.5f;
        offY = (MapH - h * scale) * 0.5f;

        var px = new Color32[MapW * MapH];
        var bg = new Color32(18, 18, 24, 255);
        for (int i = 0; i < px.Length; i++) px[i] = bg;

        // zona (yang mati lebih gelap)
        foreach (var z in LightZone.All)
        {
            Vector2 c = z.transform.position;
            Color32 col = ZoneColor(z.zoneName);
            if (z.Current != LightZone.State.On)
                col = new Color32((byte)(col.r * 0.4f), (byte)(col.g * 0.4f), (byte)(col.b * 0.4f), 255);
            DrawRect(px, c.x - z.size.x * 0.5f, c.y - z.size.y * 0.5f, c.x + z.size.x * 0.5f, c.y + z.size.y * 0.5f, col);
        }

        // furnitur dan dinding (BoxCollider2D padat), tanpa hiding spot, pemain, customer, entity
        foreach (var bc in FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
        {
            if (bc.isTrigger) continue;
            if (bc.CompareTag("Player")) continue;
            if (bc.GetComponentInParent<CustomerAI>() != null) continue;
            if (bc.GetComponentInParent<EntityAI>() != null) continue;
            string n = bc.name.ToLower();
            if (n.StartsWith("hide") || n.Contains("batas") || n.Contains("barang")) continue;

            Bounds b = bc.bounds;
            if (b.size.x > w * 0.9f && b.size.y > h * 0.9f) continue;

            Color32 col = new Color32(77, 77, 87, 255);
            string pn = bc.transform.parent != null ? bc.transform.parent.name.ToLower() : "";
            if (n.Contains("wall") || n.Contains("dinding") || pn.Contains("wall") || pn.Contains("dinding"))
                col = new Color32(6, 6, 9, 255);
            else if (n.Contains("chiller")) col = new Color32(56, 82, 107, 255);
            else if (n.Contains("rak") || n.Contains("stok") || n.Contains("keranjang")) col = new Color32(92, 77, 56, 255);
            else if (n.Contains("mesin") || n.Contains("meja") || n.Contains("timbangan") || n.Contains("kasir"))
                col = new Color32(102, 102, 117, 255);

            DrawRect(px, b.min.x, b.min.y, b.max.x, b.max.y, col);
        }

        if (mapTex == null)
        {
            mapTex = new Texture2D(MapW, MapH, TextureFormat.RGBA32, false);
            mapTex.filterMode = FilterMode.Point;
        }
        mapTex.SetPixels32(px);
        mapTex.Apply();
        mapImg.texture = mapTex;

        // label
        foreach (var z in LightZone.All) AddLabel(ZoneLabel(z.zoneName), z.transform.position, 16);
        var panel = GameObject.Find("PanelBreaker");
        if (panel != null) AddLabel("PANEL", panel.transform.position, 14);

        // Marker task aktif: hanya Mode Ekonomi (GDD: Survival tidak menampilkan marker)
        if (GameSession.Mode != "Survival")
        {
            foreach (var t in TaskBoard.Tasks)
            {
                if (t.stageTargets == null || t.stage < 0 || t.stage >= t.stageTargets.Length) continue;
                var target = t.stageTargets[t.stage];
                if (target != null) AddMarker(target.position);
            }
        }
        if (playerDot != null) playerDot.SetAsLastSibling();
    }

    static string ZoneLabel(string zoneName)
    {
        string n = zoneName.ToLower();
        if (n.Contains("gudang")) return "GUDANG";
        if (n.Contains("kasir")) return "KASIR";
        if (n.Contains("lorong a")) return "RA";
        if (n.Contains("lorong b")) return "RB";
        if (n.Contains("lorong c")) return "RC";
        return zoneName.ToUpper();
    }

    static Color32 ZoneColor(string zoneName)
    {
        string n = zoneName.ToLower();
        if (n.Contains("gudang")) return new Color32(0x2d, 0x29, 0x25, 255);
        if (n.Contains("kasir")) return new Color32(0x34, 0x36, 0x3d, 255);
        if (n.Contains("toilet")) return new Color32(0x24, 0x2e, 0x36, 255);
        if (n.Contains("staff")) return new Color32(0x29, 0x2d, 0x30, 255);
        return new Color32(0x2a, 0x2c, 0x33, 255);   // lorong
    }

    void DrawRect(Color32[] px, float wx0, float wy0, float wx1, float wy1, Color32 c)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt(PX(wx0)), 0, MapW);
        int x1 = Mathf.Clamp(Mathf.CeilToInt(PX(wx1)), 0, MapW);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(PY(wy0)), 0, MapH);
        int y1 = Mathf.Clamp(Mathf.CeilToInt(PY(wy1)), 0, MapH);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
                px[y * MapW + x] = c;
    }

    void AddLabel(string text, Vector2 worldPos, float size)
    {
        var t = MakeText(mapRect, "Label_" + text, text, size, WorldToMap(worldPos), new Vector2(120f, 24f),
                         TextAlignmentOptions.Center, new Color(0.85f, 0.85f, 0.9f, 0.8f));
        t.transform.SetAsLastSibling();
        labels.Add(t.gameObject);
        if (playerDot != null) playerDot.SetAsLastSibling();
    }

    void AddMarker(Vector2 worldPos)
    {
        var im = MakeImage(mapRect, "MarkerTask", new Color(1f, 0.55f, 0.1f, 1f), WorldToMap(worldPos), new Vector2(10f, 10f));
        im.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);   // bentuk belah ketupat
        labels.Add(im.gameObject);   // ikut dibersihkan saat peta dibuat ulang
    }

    // ================= UI =================

    void BuildUI()
    {
        if (root != null) return;

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var mod = es.AddComponent<InputSystemUIInputModule>();
            mod.AssignDefaultActions();
        }

        root = new GameObject("PauseUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 950;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        // latar redup
        var dim = MakeImage(root.transform, "Redup", new Color(0f, 0f, 0f, 0.82f), Vector2.zero, Vector2.zero);
        var drt = (RectTransform)dim.transform;
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
        drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;

        MakeText(root.transform, "Judul", "PAUSE", 44f, new Vector2(0f, 300f), new Vector2(600f, 60f),
                 TextAlignmentOptions.Center, Color.white);
        infoText = MakeText(root.transform, "Info", "", 20f, new Vector2(0f, 255f), new Vector2(1100f, 34f),
                            TextAlignmentOptions.Center, new Color(0.8f, 0.8f, 0.85f));

        // bingkai (dibuat dulu supaya berada di belakang peta)
        MakeImage(root.transform, "Bingkai", new Color(0.4f, 0.4f, 0.45f, 1f), new Vector2(0f, 30f), new Vector2(MapW + 8f, MapH + 8f));

        // mini map
        var mapGo = new GameObject("MiniMap", typeof(RectTransform), typeof(RawImage));
        mapGo.transform.SetParent(root.transform, false);
        mapRect = (RectTransform)mapGo.transform;
        mapRect.anchorMin = mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        mapRect.pivot = new Vector2(0.5f, 0.5f);
        mapRect.anchoredPosition = new Vector2(0f, 30f);
        mapRect.sizeDelta = new Vector2(MapW, MapH);
        mapImg = mapGo.GetComponent<RawImage>();
        mapImg.raycastTarget = false;

        // titik pemain (kuning, 12 px)
        var dot = MakeImage(mapRect, "Pemain", new Color(1f, 0.9f, 0.1f, 1f), Vector2.zero, new Vector2(12f, 12f));
        dot.sprite = MakeCircle();
        playerDot = (RectTransform)dot.transform;

        // tombol
        MakeButton(root.transform, "LANJUTKAN  (Esc)", new Vector2(-250f, -200f), Resume);
        MakeButton(root.transform, "PENGATURAN", new Vector2(0f, -200f), delegate { controlsPanel.SetActive(true); });
        MakeButton(root.transform, "MENU UTAMA  (M)", new Vector2(250f, -200f), ToMenu);

        // panel kontrol (pengaturan sementara)
        controlsPanel = new GameObject("PanelKontrol", typeof(RectTransform), typeof(Image));
        controlsPanel.transform.SetParent(root.transform, false);
        var crt = (RectTransform)controlsPanel.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(560f, 380f);
        crt.anchoredPosition = new Vector2(0f, 20f);
        controlsPanel.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.98f);
        MakeText(controlsPanel.transform, "T", "PENGATURAN  -  KONTROL", 26f, new Vector2(0f, 150f), new Vector2(520f, 40f),
                 TextAlignmentOptions.Center, Color.white);
        MakeText(controlsPanel.transform, "Isi",
                 "WASD / Panah   Gerak\nShift   Lari (stamina)\nE (tahan)   Tugas, breaker, periksa fenomena, bersembunyi\nE   Keluar dari persembunyian\nF   Senter (arah mengikuti mouse)\nQ   P3K\nR   Baterai cadangan\nEsc   Pause / lanjut",
                 20f, new Vector2(0f, 10f), new Vector2(520f, 240f), TextAlignmentOptions.Left, new Color(0.9f, 0.9f, 0.92f));
        MakeButton(controlsPanel.transform, "TUTUP", new Vector2(0f, -150f), delegate { controlsPanel.SetActive(false); });

        root.SetActive(false);
    }

    static Image MakeImage(Transform parent, string name, Color col, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var im = go.GetComponent<Image>();
        im.color = col;
        im.raycastTarget = false;
        return im;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, Vector2 pos, Vector2 sz,
                                    TextAlignmentOptions al, Color col)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sz;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = al;
        t.color = col;
        t.raycastTarget = false;
        return t;
    }

    static void MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var img = MakeImage(parent, "Btn " + label, new Color(0.16f, 0.16f, 0.2f, 0.98f), pos, new Vector2(230f, 50f));
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.highlightedColor = new Color(0.32f, 0.32f, 0.4f, 1f);
        cb.pressedColor = new Color(0.45f, 0.45f, 0.55f, 1f);
        b.colors = cb;
        b.onClick.AddListener(onClick);
        MakeText(img.transform, "Label", label, 20f, Vector2.zero, new Vector2(220f, 40f),
                 TextAlignmentOptions.Center, Color.white);
    }

    static Sprite MakeCircle()
    {
        const int S = 16;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = x - (S - 1) * 0.5f, dy = y - (S - 1) * 0.5f;
                tex.SetPixel(x, y, dx * dx + dy * dy <= (S * 0.5f) * (S * 0.5f) ? Color.white : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
    }
}