using System.Collections.Generic;
using System.Reflection;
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
// Nama zona dan nomor rak di mini map dibuat otomatis, berlaku di semua level dan mode.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    public float survivalGrace = 2f;          // detik (GDD: waktu entity tetap berjalan 2 detik setelah pause)

    const int MapW = 640, MapH = 352;

    // ---------- warna (senada HUD dan panel pengaturan) ----------
    static readonly Color oranye      = new Color(1f, 0.62f, 0.04f, 1f);
    static readonly Color oranyeGelap = new Color(0.24f, 0.17f, 0.08f, 1f);
    static readonly Color panelGelap  = new Color(0.07f, 0.08f, 0.10f, 1f);
    static readonly Color garis       = new Color(0.17f, 0.19f, 0.24f, 1f);
    static readonly Color teksTerang  = new Color(0.92f, 0.93f, 0.95f, 1f);
    static readonly Color teksRedup   = new Color(0.58f, 0.61f, 0.68f, 1f);
    static TMP_FontAsset fontDipakai;

    GameObject root, controlsPanel, tugasSwatch, tugasTeks;
    RectTransform mapRect, playerDot;
    RawImage mapImg;
    TextMeshProUGUI cJam, cFase, cMode, cLevel, cSkor, legendaRak;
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
                if (PengaturanTerbuka()) { /* panel pengaturan ditutup lewat tombol Batal / Simpan */ }
                else if (controlsPanel != null && controlsPanel.activeSelf) controlsPanel.SetActive(false);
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

        if (kb.mKey.wasPressedThisFrame && !PengaturanTerbuka()) ToMenu();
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
        var s = GameObject.Find("PengaturanUI");
        if (s != null) Destroy(s);
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    // Panel volume (SettingsMenu.cs). Dipanggil lewat nama supaya skrip ini tetap bisa dikompilasi
    // walaupun SettingsMenu.cs belum ada di proyek.
    void BukaPengaturan()
    {
        var tipe = System.Type.GetType("SettingsMenu");
        MethodInfo m = tipe != null ? tipe.GetMethod("Tampilkan", BindingFlags.Public | BindingFlags.Static) : null;
        if (m != null) m.Invoke(null, null);
        else Debug.LogWarning("[Pause] SettingsMenu.cs belum ada di proyek, panel pengaturan tidak bisa dibuka.");
    }

    static bool PengaturanTerbuka()
    {
        return GameObject.Find("PengaturanUI") != null;
    }

    // ================= Info =================

    void UpdateInfo()
    {
        if (cJam == null) return;
        var clk = ShiftClock.I;
        string fase = clk != null ? clk.Phase : "-";
        cJam.text = clk != null ? clk.TimeText : "--.--";
        cFase.text = fase;
        cFase.color = WarnaFase(fase);
        cMode.text = GameSession.Mode.ToUpper();
        cLevel.text = GameSession.Level.ToString();
        cSkor.text = ShiftStats.Score.ToString();
    }

    static Color WarnaFase(string fase)
    {
        switch (fase)
        {
            case "SUSPICIOUS": return new Color(1f, 0.85f, 0.3f, 1f);
            case "DANGEROUS":  return oranye;
            case "CRITICAL":
            case "FINAL":      return new Color(1f, 0.35f, 0.3f, 1f);
            default:           return teksTerang;
        }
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

    static bool Tumpang(Bounds a, Bounds b)
    {
        const float m = 0.05f;
        return a.min.x < b.max.x - m && a.max.x > b.min.x + m &&
               a.min.y < b.max.y - m && a.max.y > b.min.y + m;
    }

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
        var rak = new List<Bounds>();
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
            else if (n.Contains("rak") || n.Contains("stok") || n.Contains("keranjang"))
            {
                col = new Color32(92, 77, 56, 255);
                if (n.Contains("rak"))
                {
                    bool kembar = false;
                    for (int i = 0; i < rak.Count; i++) if (Tumpang(rak[i], b)) { kembar = true; break; }
                    if (!kembar) rak.Add(b);
                }
            }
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

        // nomor rak: atas ke bawah, lalu kiri ke kanan (urutan sama di semua level dan mode)
        rak.Sort((p, q) =>
        {
            int ya = Mathf.RoundToInt(p.center.y / 2f), yb = Mathf.RoundToInt(q.center.y / 2f);
            if (ya != yb) return yb.CompareTo(ya);
            return p.center.x.CompareTo(q.center.x);
        });
        for (int i = 0; i < rak.Count; i++)
            AddLabel("R" + (i + 1), rak[i].center, 11f, false, new Color(1f, 1f, 1f, 0.95f));

        // nama zona di tepi atas tiap zona
        foreach (var z in LightZone.All)
        {
            Vector2 c = z.transform.position;
            AddLabel(ZoneLabel(z.zoneName), new Vector2(c.x, c.y + z.size.y * 0.5f - 0.9f), 13f, true, teksTerang);
        }

        // panel breaker (Level 3 punya dua)
        var panels = new List<Transform>();
        foreach (var tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (tr.name == "PanelBreaker") panels.Add(tr);
        panels.Sort((p, q) => q.position.y.CompareTo(p.position.y));
        for (int i = 0; i < panels.Count; i++)
            AddLabel(panels.Count > 1 ? "BREAKER " + (i + 1) : "BREAKER", panels[i].position, 12f, true, oranye);

        // keterangan: rak apa saja di tiap zona
        var zonaUrut = new List<LightZone>(LightZone.All);
        zonaUrut.Sort((p, q) =>
        {
            int ya = Mathf.RoundToInt(p.transform.position.y), yb = Mathf.RoundToInt(q.transform.position.y);
            if (ya != yb) return yb.CompareTo(ya);
            return p.transform.position.x.CompareTo(q.transform.position.x);
        });
        var dipakai = new bool[rak.Count];
        var sb = new System.Text.StringBuilder();
        foreach (var z in zonaUrut)
        {
            Vector2 c = z.transform.position;
            var ids = new List<string>();
            for (int i = 0; i < rak.Count; i++)
            {
                if (dipakai[i]) continue;
                Vector2 rc = rak[i].center;
                if (Mathf.Abs(rc.x - c.x) <= z.size.x * 0.5f && Mathf.Abs(rc.y - c.y) <= z.size.y * 0.5f)
                {
                    ids.Add("R" + (i + 1));
                    dipakai[i] = true;
                }
            }
            if (ids.Count == 0) continue;
            sb.Append("<color=#FF9F0A>").Append(ZoneLabel(z.zoneName)).Append("</color>  ")
              .Append(string.Join(" ", ids)).Append("\n");
        }
        if (legendaRak != null) legendaRak.text = sb.Length > 0 ? sb.ToString() : "-";

        // Marker task aktif: hanya Mode Ekonomi (GDD: Survival tidak menampilkan marker)
        bool ekonomi = GameSession.Mode != "Survival";
        if (tugasSwatch != null) tugasSwatch.SetActive(ekonomi);
        if (tugasTeks != null) tugasTeks.SetActive(ekonomi);
        if (ekonomi)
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
        if (n.Contains("staf") || n.Contains("staff")) return "STAF";
        if (n.Contains("toilet")) return "TOILET";
        if (n.Contains("kasir")) return "KASIR";
        if (n.Contains("luar")) return "AREA LUAR";
        if (n.Contains("bawah") || n.Contains("basement")) return "BASEMENT";
        if (n.Contains("lorong a")) return "LORONG A";
        if (n.Contains("lorong b")) return "LORONG B";
        if (n.Contains("lorong c")) return "LORONG C";
        return zoneName.ToUpper();
    }

    static Color32 ZoneColor(string zoneName)
    {
        string n = zoneName.ToLower();
        if (n.Contains("gudang")) return new Color32(0x2d, 0x29, 0x25, 255);
        if (n.Contains("kasir")) return new Color32(0x34, 0x36, 0x3d, 255);
        if (n.Contains("toilet")) return new Color32(0x24, 0x2e, 0x36, 255);
        if (n.Contains("staf") || n.Contains("staff")) return new Color32(0x29, 0x2d, 0x30, 255);
        if (n.Contains("luar")) return new Color32(0x22, 0x2a, 0x26, 255);
        if (n.Contains("bawah") || n.Contains("basement")) return new Color32(0x25, 0x24, 0x30, 255);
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

    void AddLabel(string text, Vector2 worldPos, float size, bool plat, Color warna)
    {
        Vector2 pos = WorldToMap(worldPos);
        if (plat)
        {
            var p = MakeImage(mapRect, "Plat_" + text, new Color(0f, 0f, 0f, 0.6f), pos,
                              new Vector2(text.Length * size * 0.62f + 10f, size + 8f));
            labels.Add(p.gameObject);
        }
        var t = MakeText(mapRect, "Label_" + text, text, size, pos, new Vector2(140f, size + 10f),
                         TextAlignmentOptions.Center, warna);
        labels.Add(t.gameObject);
    }

    void AddMarker(Vector2 worldPos)
    {
        var im = MakeImage(mapRect, "MarkerTask", oranye, WorldToMap(worldPos), new Vector2(10f, 10f));
        im.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);   // bentuk belah ketupat
        labels.Add(im.gameObject);   // ikut dibersihkan saat peta dibuat ulang
    }

    // ================= UI =================

    // Pakai font yang sama dengan HUD (kalau ada), supaya tampilannya senada
    void SiapkanFont()
    {
        if (fontDipakai != null) return;
        TMP_FontAsset cadangan = null;
        foreach (var t in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.font == null) continue;
            if (root != null && t.transform.IsChildOf(root.transform)) continue;
            if (t.font.name.ToLower().Contains("jetbrains")) { fontDipakai = t.font; return; }
            if (cadangan == null) cadangan = t.font;
        }
        fontDipakai = cadangan;
    }

    void BuildUI()
    {
        if (root != null) return;
        SiapkanFont();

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
        var dim = MakeImage(root.transform, "Redup", new Color(0.02f, 0.03f, 0.04f, 0.9f), Vector2.zero, Vector2.zero);
        var drt = (RectTransform)dim.transform;
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
        drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
        dim.raycastTarget = true;   // klik tidak tembus ke game

        MakeText(root.transform, "Judul", "PAUSE", 46f, new Vector2(0f, 315f), new Vector2(600f, 60f),
                 TextAlignmentOptions.Center, oranye, FontStyles.Bold);

        // info: lima kotak
        cJam = MakeChip("JAM", -404f);
        cFase = MakeChip("FASE", -202f);
        cMode = MakeChip("MODE", 0f);
        cLevel = MakeChip("LEVEL", 202f);
        cSkor = MakeChip("SKOR", 404f);

        // bingkai peta (dibuat dulu supaya berada di belakang peta)
        MakeImage(root.transform, "Bingkai", garis, new Vector2(0f, 30f), new Vector2(MapW + 8f, MapH + 8f));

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

        BuildLegend();

        // tombol
        MakeButton(root.transform, "LANJUTKAN  (Esc)", new Vector2(-366f, -200f), Resume, true);
        MakeButton(root.transform, "PENGATURAN", new Vector2(-122f, -200f), BukaPengaturan, false);
        MakeButton(root.transform, "KONTROL", new Vector2(122f, -200f), delegate { controlsPanel.SetActive(true); }, false);
        MakeButton(root.transform, "MENU UTAMA  (M)", new Vector2(366f, -200f), ToMenu, false);
        MakeText(root.transform, "Petunjuk", "Esc  lanjut     |     M  menu utama", 15f, new Vector2(0f, -262f),
                 new Vector2(700f, 24f), TextAlignmentOptions.Center, teksRedup);

        BuildControls();
        root.SetActive(false);
    }

    // Kotak kecil berisi judul dan nilai (jam, fase, mode, level, skor)
    TextMeshProUGUI MakeChip(string judul, float x)
    {
        MakeImage(root.transform, "Chip_" + judul, garis, new Vector2(x, 262f), new Vector2(194f, 56f));
        MakeImage(root.transform, "ChipIsi_" + judul, panelGelap, new Vector2(x, 262f), new Vector2(190f, 52f));
        MakeText(root.transform, "ChipJudul_" + judul, judul, 13f, new Vector2(x, 278f), new Vector2(190f, 18f),
                 TextAlignmentOptions.Center, teksRedup);
        return MakeText(root.transform, "ChipNilai_" + judul, "-", 24f, new Vector2(x, 256f), new Vector2(190f, 30f),
                        TextAlignmentOptions.Center, teksTerang, FontStyles.Bold);
    }

    // Panel keterangan di kanan peta
    void BuildLegend()
    {
        float cx = 484f, cy = 30f;
        MakeImage(root.transform, "LegendaBingkai", garis, new Vector2(cx, cy), new Vector2(288f, MapH + 8f));
        MakeImage(root.transform, "LegendaIsi", panelGelap, new Vector2(cx, cy), new Vector2(284f, MapH + 4f));
        MakeText(root.transform, "LegendaJudul", "KETERANGAN", 16f, new Vector2(cx, cy + 160f), new Vector2(260f, 24f),
                 TextAlignmentOptions.Center, oranye, FontStyles.Bold);

        string[] nama = { "Rak", "Chiller", "Kasir / meja", "Dinding" };
        Color[] warna =
        {
            new Color32(92, 77, 56, 255), new Color32(56, 82, 107, 255),
            new Color32(102, 102, 117, 255), new Color32(30, 30, 36, 255)
        };
        for (int i = 0; i < nama.Length; i++)
        {
            float y = cy + 126f - 22f * i;
            Swatch(root.transform, new Vector2(cx - 112f, y), warna[i]);
            MakeText(root.transform, "Legenda_" + nama[i], nama[i], 15f, new Vector2(cx + 4f, y), new Vector2(200f, 22f),
                     TextAlignmentOptions.Left, teksTerang);
        }

        var kamu = Swatch(root.transform, new Vector2(cx - 112f, cy + 38f), new Color(1f, 0.9f, 0.1f, 1f));
        kamu.sprite = MakeCircle();
        MakeText(root.transform, "Legenda_Kamu", "Kamu", 15f, new Vector2(cx + 4f, cy + 38f), new Vector2(200f, 22f),
                 TextAlignmentOptions.Left, teksTerang);

        var tugas = Swatch(root.transform, new Vector2(cx - 112f, cy + 16f), oranye);
        tugas.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        tugasSwatch = tugas.gameObject;
        tugasTeks = MakeText(root.transform, "Legenda_Tugas", "Tugas", 15f, new Vector2(cx + 4f, cy + 16f), new Vector2(200f, 22f),
                             TextAlignmentOptions.Left, teksTerang).gameObject;

        MakeText(root.transform, "RakJudul", "NOMOR RAK", 14f, new Vector2(cx, cy - 14f), new Vector2(260f, 22f),
                 TextAlignmentOptions.Center, oranye, FontStyles.Bold);
        legendaRak = MakeText(root.transform, "RakDaftar", "-", 14f, new Vector2(cx, cy - 100f), new Vector2(256f, 140f),
                              TextAlignmentOptions.TopLeft, teksTerang);
    }

    // Panel daftar tombol
    void BuildControls()
    {
        controlsPanel = new GameObject("PanelKontrol", typeof(RectTransform), typeof(Image));
        controlsPanel.transform.SetParent(root.transform, false);
        var crt = (RectTransform)controlsPanel.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(640f, 440f);
        crt.anchoredPosition = new Vector2(0f, 10f);
        controlsPanel.GetComponent<Image>().color = panelGelap;
        var ol = controlsPanel.AddComponent<Outline>();
        ol.effectColor = oranye;
        ol.effectDistance = new Vector2(2f, -2f);

        MakeText(controlsPanel.transform, "T", "KONTROL  //  CONTROLS", 26f, new Vector2(0f, 185f), new Vector2(580f, 40f),
                 TextAlignmentOptions.Center, oranye, FontStyles.Bold);
        MakeImage(controlsPanel.transform, "Garis", garis, new Vector2(0f, 150f), new Vector2(580f, 2f));

        string k = "<color=#FF9F0A>";
        string e = "</color><pos=34%>";
        string isi =
            k + "WASD / Panah" + e + "Gerak\n" +
            k + "Shift" + e + "Lari (stamina)\n" +
            k + "E (tahan)" + e + "Tugas, breaker, sembunyi\n" +
            k + "E" + e + "Keluar dari persembunyian\n" +
            k + "F" + e + "Senter (arah mengikuti mouse)\n" +
            k + "Q" + e + "P3K\n" +
            k + "R" + e + "Baterai cadangan\n" +
            k + "Esc" + e + "Pause / lanjut\n" +
            k + "M" + e + "Menu utama (saat pause)";
        var t = MakeText(controlsPanel.transform, "Isi", isi, 19f, new Vector2(0f, -5f), new Vector2(580f, 280f),
                         TextAlignmentOptions.TopLeft, teksTerang);
        t.lineSpacing = 6f;

        MakeButton(controlsPanel.transform, "TUTUP", new Vector2(0f, -185f), delegate { controlsPanel.SetActive(false); }, true);
    }

    static Image Swatch(Transform parent, Vector2 pos, Color c)
    {
        var im = MakeImage(parent, "Swatch", c, pos, new Vector2(14f, 14f));
        var ol = im.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.45f, 0.47f, 0.55f, 1f);
        ol.effectDistance = new Vector2(1f, -1f);
        return im;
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
                                    TextAlignmentOptions al, Color col, FontStyles gaya = FontStyles.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sz;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (fontDipakai != null) t.font = fontDipakai;
        t.text = text;
        t.fontSize = size;
        t.alignment = al;
        t.fontStyle = gaya;
        t.color = col;
        t.raycastTarget = false;
        return t;
    }

    static void MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick, bool utama)
    {
        Color dasar = utama ? oranyeGelap : new Color(0.10f, 0.12f, 0.15f, 1f);
        Color tepi = utama ? oranye : garis;
        Color tulisan = utama ? oranye : teksTerang;

        var img = MakeImage(parent, "Btn " + label, dasar, pos, new Vector2(230f, 50f));
        img.raycastTarget = true;
        var ol = img.gameObject.AddComponent<Outline>();
        ol.effectColor = tepi;
        ol.effectDistance = new Vector2(2f, -2f);

        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        cb.highlightedColor = Color.white;
        cb.selectedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        b.colors = cb;
        b.onClick.AddListener(onClick);

        MakeText(img.transform, "Label", label, 19f, Vector2.zero, new Vector2(224f, 40f),
                 TextAlignmentOptions.Center, tulisan, FontStyles.Bold);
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