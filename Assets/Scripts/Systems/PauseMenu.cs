using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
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
// Mini map punya dua tombol lantai: L1 (toko) dan B1 (basement). Level tanpa basement hanya punya L1.
// Nama zona di tengah tiap zona, nomor rak dibuat otomatis, berlaku di semua level dan mode.
// Nomor rak bisa diatur sendiri: beri nama objek rak "#angka", misalnya "Rak Kiri #3".
// Panel pengaturan volume ada di dalam skrip ini (tidak butuh SettingsMenu.cs).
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

    class RakItem { public Bounds b; public int no; }

    GameObject root, controlsPanel, settingsPanel, tugasSwatch, tugasTeks;
    RectTransform mapRect, playerDot;
    RawImage mapImg;
    TextMeshProUGUI cJam, cFase, cMode, cLevel, cSkor, legendaRak, rakJudul;
    Texture2D mapTex;
    readonly List<GameObject> labels = new List<GameObject>();

    // lantai mini map: 0 = L1 (toko), 1 = B1 (basement)
    int lantai;
    bool adaBasement;
    Rect floorR;
    Image tombolL1, tombolB1;
    Outline olL1, olB1;
    TextMeshProUGUI teksL1, teksB1;

    // panel pengaturan
    Slider sliderUtama, sliderEfek, sliderMusik;
    TextMeshProUGUI persenUtama, persenEfek, persenMusik;
    float awalUtama, awalEfek, awalMusik;
    float terakhirContoh;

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

    bool PengaturanTerbuka()
    {
        return settingsPanel != null && settingsPanel.activeSelf;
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
                if (PengaturanTerbuka()) BatalPengaturan();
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
        lantai = LantaiPemain();     // peta langsung menampilkan lantai tempat pemain berada
        RebuildMap();
        root.SetActive(true);
        controlsPanel.SetActive(false);
        settingsPanel.SetActive(false);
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

    // ================= Pengaturan volume =================
    // AudioManager dibaca lewat nama supaya skrip ini tetap bisa dikompilasi
    // apa pun bentuk AudioManager-nya. Nilai juga disimpan ke PlayerPrefs.

    static float AmbilVol(string nama, string kunci, float def)
    {
        var tipe = typeof(AudioManager);
        var p = tipe.GetProperty(nama, BindingFlags.Public | BindingFlags.Static);
        if (p != null && p.CanRead && p.PropertyType == typeof(float)) return (float)p.GetValue(null, null);
        var f = tipe.GetField(nama, BindingFlags.Public | BindingFlags.Static);
        if (f != null && f.FieldType == typeof(float)) return (float)f.GetValue(null);
        return PlayerPrefs.GetFloat(kunci, def);
    }

    static void AturVol(string nama, string kunci, float v)
    {
        var tipe = typeof(AudioManager);
        var p = tipe.GetProperty(nama, BindingFlags.Public | BindingFlags.Static);
        var f = tipe.GetField(nama, BindingFlags.Public | BindingFlags.Static);
        if (p != null && p.CanWrite && p.PropertyType == typeof(float)) p.SetValue(null, v, null);
        else if (f != null && f.FieldType == typeof(float)) f.SetValue(null, v);
        PlayerPrefs.SetFloat(kunci, v);
    }

    static string Persen(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }

    // bunyi contoh saat slider Efek digeser
    void MainkanContoh()
    {
        if (Time.unscaledTime - terakhirContoh < 0.3f) return;
        terakhirContoh = Time.unscaledTime;

        MethodInfo m = null;
        foreach (var mm in typeof(AudioManager).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            if (mm.Name == "Efek") { m = mm; break; }
        if (m == null) return;

        var ps = m.GetParameters();
        if (ps.Length == 0 || ps[0].ParameterType != typeof(string)) return;

        object target = null;
        if (!m.IsStatic)
        {
            target = FindFirstObjectByType<AudioManager>();
            if (target == null) return;
        }
        var args = new object[ps.Length];
        for (int i = 0; i < ps.Length; i++)
        {
            if (i == 0) args[i] = "sfx_pintu_buka";
            else if (ps[i].HasDefaultValue) args[i] = ps[i].DefaultValue;
            else args[i] = ps[i].ParameterType.IsValueType ? System.Activator.CreateInstance(ps[i].ParameterType) : null;
        }
        m.Invoke(target, args);
    }

    void BukaPengaturan()
    {
        awalUtama = AmbilVol("VolumeUtama", "Vol_Utama", 0.8f);
        awalEfek = AmbilVol("VolumeEfek", "Vol_Efek", 0.9f);
        awalMusik = AmbilVol("VolumeMusik", "Vol_Musik", 0.5f);

        sliderUtama.SetValueWithoutNotify(awalUtama);
        sliderEfek.SetValueWithoutNotify(awalEfek);
        sliderMusik.SetValueWithoutNotify(awalMusik);
        persenUtama.text = Persen(awalUtama);
        persenEfek.text = Persen(awalEfek);
        persenMusik.text = Persen(awalMusik);

        settingsPanel.SetActive(true);
        settingsPanel.transform.SetAsLastSibling();
    }

    void SimpanPengaturan()
    {
        PlayerPrefs.Save();
        settingsPanel.SetActive(false);
    }

    void BatalPengaturan()
    {
        AturVol("VolumeUtama", "Vol_Utama", awalUtama);
        AturVol("VolumeEfek", "Vol_Efek", awalEfek);
        AturVol("VolumeMusik", "Vol_Musik", awalMusik);
        PlayerPrefs.Save();
        settingsPanel.SetActive(false);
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

    // titik kuning hanya tampil kalau pemain berada di lantai yang sedang dilihat
    void UpdatePlayerDot()
    {
        if (playerDot == null || player == null) return;
        bool di = Di(floorR, player.position, 1.5f);
        if (playerDot.gameObject.activeSelf != di) playerDot.gameObject.SetActive(di);
        if (di) playerDot.anchoredPosition = WorldToMap(player.position);
    }

    // ================= Lantai =================

    static bool IsBasement(string zoneName)
    {
        string n = zoneName.ToLower();
        return n.Contains("bawah") || n.Contains("basement");
    }

    static Rect RectZona(LightZone z)
    {
        Vector2 c = z.transform.position;
        return new Rect(c.x - z.size.x * 0.5f, c.y - z.size.y * 0.5f, z.size.x, z.size.y);
    }

    static bool Di(Rect r, Vector2 p, float margin)
    {
        return p.x >= r.xMin - margin && p.x <= r.xMax + margin &&
               p.y >= r.yMin - margin && p.y <= r.yMax + margin;
    }

    int LantaiPemain()
    {
        if (player == null) return 0;
        foreach (var z in LightZone.All)
            if (IsBasement(z.zoneName) && Di(RectZona(z), player.position, 1.5f)) return 1;
        return 0;
    }

    void PilihLantai(int l)
    {
        lantai = l;
        RebuildMap();
    }

    void UpdateTombolLantai()
    {
        if (tombolL1 == null) return;
        tombolL1.gameObject.SetActive(adaBasement);
        tombolB1.gameObject.SetActive(adaBasement);
        StyleTombol(tombolL1, olL1, teksL1, lantai == 0);
        StyleTombol(tombolB1, olB1, teksB1, lantai == 1);
    }

    static void StyleTombol(Image img, Outline ol, TextMeshProUGUI txt, bool aktif)
    {
        img.color = aktif ? oranyeGelap : new Color(0.07f, 0.08f, 0.10f, 0.92f);
        ol.effectColor = aktif ? oranye : garis;
        txt.color = aktif ? oranye : teksRedup;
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

        // ada basement atau tidak, lalu zona milik lantai yang dipilih
        adaBasement = false;
        foreach (var z in LightZone.All) if (IsBasement(z.zoneName)) adaBasement = true;
        if (!adaBasement) lantai = 0;

        var zl = new List<LightZone>();
        foreach (var z in LightZone.All)
            if (IsBasement(z.zoneName) == (lantai == 1)) zl.Add(z);
        if (zl.Count == 0)
        {
            lantai = 0;
            foreach (var z in LightZone.All) zl.Add(z);
        }

        // batas dunia hanya dari zona lantai ini
        xMin = float.MaxValue; yMin = float.MaxValue; xMax = float.MinValue; yMax = float.MinValue;
        foreach (var z in zl)
        {
            Rect r = RectZona(z);
            xMin = Mathf.Min(xMin, r.xMin); xMax = Mathf.Max(xMax, r.xMax);
            yMin = Mathf.Min(yMin, r.yMin); yMax = Mathf.Max(yMax, r.yMax);
        }
        if (xMin > xMax) { xMin = 0f; yMin = 0f; xMax = 30f; yMax = 18f; }
        floorR = new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
        xMin -= 0.5f; yMin -= 0.5f; xMax += 0.5f; yMax += 0.5f;

        float w = xMax - xMin, h = yMax - yMin;
        scale = Mathf.Min(MapW / w, MapH / h);
        offX = (MapW - w * scale) * 0.5f;
        offY = (MapH - h * scale) * 0.5f;

        var px = new Color32[MapW * MapH];
        var bg = new Color32(18, 18, 24, 255);
        for (int i = 0; i < px.Length; i++) px[i] = bg;

        // zona (yang mati lebih gelap)
        foreach (var z in zl)
        {
            Vector2 c = z.transform.position;
            Color32 col = ZoneColor(z.zoneName);
            if (z.Current != LightZone.State.On)
                col = new Color32((byte)(col.r * 0.4f), (byte)(col.g * 0.4f), (byte)(col.b * 0.4f), 255);
            DrawRect(px, c.x - z.size.x * 0.5f, c.y - z.size.y * 0.5f, c.x + z.size.x * 0.5f, c.y + z.size.y * 0.5f, col);
        }

        // furnitur dan dinding (BoxCollider2D padat). Semua rak di semua lantai dicatat
        // (supaya nomornya tetap sama di L1 dan B1), tapi yang digambar hanya lantai ini.
        var rak = new List<RakItem>();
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
            bool dil = Di(floorR, b.center, 1.5f);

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
                    // nomor manual: nama objek mengandung "#angka"
                    int manual = 0;
                    var mt = Regex.Match(bc.name, @"#(\d+)");
                    if (mt.Success) int.TryParse(mt.Groups[1].Value, out manual);

                    int kembar = -1;
                    for (int i = 0; i < rak.Count; i++) if (Tumpang(rak[i].b, b)) { kembar = i; break; }
                    if (kembar < 0) rak.Add(new RakItem { b = b, no = manual });
                    else if (manual > 0 && rak[kembar].no == 0) { rak[kembar].b = b; rak[kembar].no = manual; }
                }
            }
            else if (n.Contains("mesin") || n.Contains("meja") || n.Contains("timbangan") || n.Contains("kasir"))
                col = new Color32(102, 102, 117, 255);

            if (dil) DrawRect(px, b.min.x, b.min.y, b.max.x, b.max.y, col);
        }

        if (mapTex == null)
        {
            mapTex = new Texture2D(MapW, MapH, TextureFormat.RGBA32, false);
            mapTex.filterMode = FilterMode.Point;
        }
        mapTex.SetPixels32(px);
        mapTex.Apply();
        mapImg.texture = mapTex;

        // nomor rak otomatis (atas ke bawah, lalu kiri ke kanan) untuk rak tanpa "#angka"
        var dipakaiNo = new HashSet<int>();
        foreach (var r in rak) if (r.no > 0) dipakaiNo.Add(r.no);
        var otomatis = new List<RakItem>();
        foreach (var r in rak) if (r.no == 0) otomatis.Add(r);
        otomatis.Sort((p, q) =>
        {
            int ya = Mathf.RoundToInt(p.b.center.y / 2f), yb = Mathf.RoundToInt(q.b.center.y / 2f);
            if (ya != yb) return yb.CompareTo(ya);
            return p.b.center.x.CompareTo(q.b.center.x);
        });
        int nomor = 1;
        foreach (var r in otomatis)
        {
            while (dipakaiNo.Contains(nomor)) nomor++;
            r.no = nomor;
            dipakaiNo.Add(nomor);
        }

        // nama zona di tengah tiap zona (digambar dulu supaya nomor rak berada di atasnya)
        foreach (var z in zl)
            AddLabel(ZoneLabel(z.zoneName), z.transform.position, 13f, true, teksTerang);

        foreach (var r in rak)
            if (Di(floorR, r.b.center, 1.5f))
                AddLabel("R" + r.no, r.b.center, 11f, false, new Color(1f, 1f, 1f, 0.95f));

        // panel breaker (nomor global: Breaker 1 di toko, Breaker 2 di basement)
        var panels = new List<Transform>();
        foreach (var tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (tr.name == "PanelBreaker") panels.Add(tr);
        panels.Sort((p, q) => q.position.y.CompareTo(p.position.y));
        for (int i = 0; i < panels.Count; i++)
            if (Di(floorR, panels[i].position, 1.5f))
                AddLabel(panels.Count > 1 ? "BREAKER " + (i + 1) : "BREAKER", panels[i].position, 12f, true, oranye);

        // keterangan: rak apa saja di tiap zona lantai ini
        var zonaUrut = new List<LightZone>(zl);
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
            var ids = new List<int>();
            for (int i = 0; i < rak.Count; i++)
            {
                if (dipakai[i]) continue;
                Vector2 rc = rak[i].b.center;
                if (Mathf.Abs(rc.x - c.x) <= z.size.x * 0.5f && Mathf.Abs(rc.y - c.y) <= z.size.y * 0.5f)
                {
                    ids.Add(rak[i].no);
                    dipakai[i] = true;
                }
            }
            if (ids.Count == 0) continue;
            ids.Sort();
            var teks = new List<string>();
            foreach (int id in ids) teks.Add("R" + id);
            sb.Append("<color=#FF9F0A>").Append(ZoneLabel(z.zoneName)).Append("</color>\n")
              .Append(string.Join(" ", teks)).Append("\n\n");
        }
        if (legendaRak != null) legendaRak.text = sb.Length > 0 ? sb.ToString() : "-";
        if (rakJudul != null) rakJudul.text = adaBasement ? "NOMOR RAK  " + (lantai == 1 ? "B1" : "L1") : "NOMOR RAK";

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
                if (target != null && Di(floorR, target.position, 1.5f)) AddMarker(target.position);
            }
        }
        if (playerDot != null) playerDot.SetAsLastSibling();
        UpdateTombolLantai();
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

        // mini map (tepat di tengah)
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

        // tombol lantai di pojok kanan atas peta: L1 (toko) dan B1 (basement)
        MakeTombolLantai("L1", new Vector2(246f, 188f), delegate { PilihLantai(0); }, out tombolL1, out olL1, out teksL1);
        MakeTombolLantai("B1", new Vector2(292f, 188f), delegate { PilihLantai(1); }, out tombolB1, out olB1, out teksB1);

        BuildLegend();

        // tombol (satu baris, simetris di tengah)
        MakeButton(root.transform, "LANJUTKAN  (Esc)", new Vector2(-366f, -200f), Resume, true);
        MakeButton(root.transform, "PENGATURAN", new Vector2(-122f, -200f), BukaPengaturan, false);
        MakeButton(root.transform, "KONTROL", new Vector2(122f, -200f), delegate { controlsPanel.SetActive(true); }, false);
        MakeButton(root.transform, "MENU UTAMA  (M)", new Vector2(366f, -200f), ToMenu, false);
        MakeText(root.transform, "Petunjuk", "Esc  lanjut     |     M  menu utama", 15f, new Vector2(0f, -262f),
                 new Vector2(700f, 24f), TextAlignmentOptions.Center, teksRedup);

        BuildControls();
        BuildSettings();
        root.SetActive(false);
    }

    // Tombol kecil pemilih lantai
    void MakeTombolLantai(string label, Vector2 pos, UnityEngine.Events.UnityAction onClick,
                          out Image img, out Outline ol, out TextMeshProUGUI txt)
    {
        img = MakeImage(root.transform, "Lantai_" + label, panelGelap, pos, new Vector2(42f, 28f));
        img.raycastTarget = true;
        ol = img.gameObject.AddComponent<Outline>();
        ol.effectDistance = new Vector2(2f, -2f);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        b.colors = cb;
        b.onClick.AddListener(onClick);
        txt = MakeText(img.transform, "Label", label, 17f, Vector2.zero, new Vector2(42f, 28f),
                       TextAlignmentOptions.Center, teksRedup, FontStyles.Bold);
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

    // Dua panel di kiri dan kanan peta, supaya susunannya seimbang
    void BuildLegend()
    {
        const float cy = 30f, lebar = 250f;
        float xKiri = -(MapW * 0.5f + 12f + lebar * 0.5f);
        float xKanan = -xKiri;

        // ---------- KIRI: keterangan warna ----------
        MakeImage(root.transform, "KeteranganBingkai", garis, new Vector2(xKiri, cy), new Vector2(lebar + 4f, MapH + 8f));
        MakeImage(root.transform, "KeteranganIsi", panelGelap, new Vector2(xKiri, cy), new Vector2(lebar, MapH + 4f));
        MakeText(root.transform, "KeteranganJudul", "KETERANGAN", 16f, new Vector2(xKiri, cy + 156f), new Vector2(lebar - 20f, 24f),
                 TextAlignmentOptions.Center, oranye, FontStyles.Bold);

        string[] nama = { "Rak", "Chiller", "Kasir / meja", "Dinding" };
        Color[] warna =
        {
            new Color32(92, 77, 56, 255), new Color32(56, 82, 107, 255),
            new Color32(102, 102, 117, 255), new Color32(30, 30, 36, 255)
        };
        for (int i = 0; i < nama.Length; i++)
        {
            float y = cy + 112f - 34f * i;
            Swatch(root.transform, new Vector2(xKiri - 80f, y), warna[i]);
            MakeText(root.transform, "Keterangan_" + nama[i], nama[i], 16f, new Vector2(xKiri + 20f, y), new Vector2(150f, 24f),
                     TextAlignmentOptions.Left, teksTerang);
        }

        var kamu = Swatch(root.transform, new Vector2(xKiri - 80f, cy - 24f), new Color(1f, 0.9f, 0.1f, 1f));
        kamu.sprite = MakeCircle();
        MakeText(root.transform, "Keterangan_Kamu", "Kamu", 16f, new Vector2(xKiri + 20f, cy - 24f), new Vector2(150f, 24f),
                 TextAlignmentOptions.Left, teksTerang);

        var tugas = Swatch(root.transform, new Vector2(xKiri - 80f, cy - 58f), oranye);
        tugas.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        tugasSwatch = tugas.gameObject;
        tugasTeks = MakeText(root.transform, "Keterangan_Tugas", "Tugas", 16f, new Vector2(xKiri + 20f, cy - 58f), new Vector2(150f, 24f),
                             TextAlignmentOptions.Left, teksTerang).gameObject;

        MakeText(root.transform, "KeteranganCatatan", "Zona gelap = lampu mati", 13f, new Vector2(xKiri, cy - 150f), new Vector2(lebar - 20f, 22f),
                 TextAlignmentOptions.Center, teksRedup);

        // ---------- KANAN: nomor rak per zona ----------
        MakeImage(root.transform, "RakBingkai", garis, new Vector2(xKanan, cy), new Vector2(lebar + 4f, MapH + 8f));
        MakeImage(root.transform, "RakIsi", panelGelap, new Vector2(xKanan, cy), new Vector2(lebar, MapH + 4f));
        rakJudul = MakeText(root.transform, "RakJudul", "NOMOR RAK", 16f, new Vector2(xKanan, cy + 156f), new Vector2(lebar - 20f, 24f),
                            TextAlignmentOptions.Center, oranye, FontStyles.Bold);
        legendaRak = MakeText(root.transform, "RakDaftar", "-", 14f, new Vector2(xKanan, cy - 12f), new Vector2(lebar - 28f, 300f),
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

    // Panel volume (Utama, Efek, Musik)
    void BuildSettings()
    {
        settingsPanel = new GameObject("PanelPengaturan", typeof(RectTransform), typeof(Image));
        settingsPanel.transform.SetParent(root.transform, false);
        var srt = (RectTransform)settingsPanel.transform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
        srt.pivot = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(640f, 420f);
        srt.anchoredPosition = new Vector2(0f, 10f);
        settingsPanel.GetComponent<Image>().color = panelGelap;
        var ol = settingsPanel.AddComponent<Outline>();
        ol.effectColor = oranye;
        ol.effectDistance = new Vector2(2f, -2f);

        var p = settingsPanel.transform;
        MakeText(p, "T", "PENGATURAN  //  SETTINGS", 26f, new Vector2(0f, 175f), new Vector2(580f, 40f),
                 TextAlignmentOptions.Center, oranye, FontStyles.Bold);
        MakeImage(p, "Garis", garis, new Vector2(0f, 140f), new Vector2(580f, 2f));
        MakeText(p, "Header", "[ AUDIO CONFIG ]", 16f, new Vector2(-115f, 112f), new Vector2(360f, 22f),
                 TextAlignmentOptions.Left, teksRedup);

        // tiga baris slider: label di kiri, slider di tengah, persen di kanan
        MakeText(p, "LabelUtama", "VOLUME UTAMA", 18f, new Vector2(-195f, 72f), new Vector2(200f, 28f),
                 TextAlignmentOptions.Left, teksTerang);
        persenUtama = MakeText(p, "PersenUtama", "80%", 18f, new Vector2(245f, 72f), new Vector2(90f, 28f),
                               TextAlignmentOptions.Right, teksTerang, FontStyles.Bold);
        sliderUtama = MakeSlider(p, new Vector2(20f, 72f), 300f, 0.8f, delegate (float v)
        {
            AturVol("VolumeUtama", "Vol_Utama", v);
            persenUtama.text = Persen(v);
        });

        MakeText(p, "LabelEfek", "EFEK SUARA", 18f, new Vector2(-195f, 16f), new Vector2(200f, 28f),
                 TextAlignmentOptions.Left, teksTerang);
        persenEfek = MakeText(p, "PersenEfek", "90%", 18f, new Vector2(245f, 16f), new Vector2(90f, 28f),
                              TextAlignmentOptions.Right, teksTerang, FontStyles.Bold);
        sliderEfek = MakeSlider(p, new Vector2(20f, 16f), 300f, 0.9f, delegate (float v)
        {
            AturVol("VolumeEfek", "Vol_Efek", v);
            persenEfek.text = Persen(v);
            MainkanContoh();
        });

        MakeText(p, "LabelMusik", "MUSIK", 18f, new Vector2(-195f, -40f), new Vector2(200f, 28f),
                 TextAlignmentOptions.Left, teksTerang);
        persenMusik = MakeText(p, "PersenMusik", "50%", 18f, new Vector2(245f, -40f), new Vector2(90f, 28f),
                               TextAlignmentOptions.Right, teksTerang, FontStyles.Bold);
        sliderMusik = MakeSlider(p, new Vector2(20f, -40f), 300f, 0.5f, delegate (float v)
        {
            AturVol("VolumeMusik", "Vol_Musik", v);
            persenMusik.text = Persen(v);
        });

        MakeImage(p, "Garis2", garis, new Vector2(0f, -90f), new Vector2(580f, 2f));
        MakeButton(p, "BATAL", new Vector2(-130f, -140f), BatalPengaturan, false);
        MakeButton(p, "SIMPAN", new Vector2(130f, -140f), SimpanPengaturan, true);
    }

    static Slider MakeSlider(Transform parent, Vector2 pos, float lebar, float nilaiAwal, UnityEngine.Events.UnityAction<float> onChange)
    {
        var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(lebar, 22f);

        // latar batang
        var bg = MakeImage(go.transform, "Background", new Color(0.12f, 0.14f, 0.18f, 1f), Vector2.zero, Vector2.zero);
        bg.raycastTarget = true;
        var brt = (RectTransform)bg.transform;
        brt.anchorMin = new Vector2(0f, 0.25f); brt.anchorMax = new Vector2(1f, 0.75f);
        brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;

        // area isi
        var fa = new GameObject("Fill Area", typeof(RectTransform));
        fa.transform.SetParent(go.transform, false);
        var fart = (RectTransform)fa.transform;
        fart.anchorMin = new Vector2(0f, 0.25f); fart.anchorMax = new Vector2(1f, 0.75f);
        fart.offsetMin = Vector2.zero; fart.offsetMax = Vector2.zero;

        var fill = MakeImage(fa.transform, "Fill", oranye, Vector2.zero, Vector2.zero);
        var frt = (RectTransform)fill.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;

        // area pegangan
        var ha = new GameObject("Handle Slide Area", typeof(RectTransform));
        ha.transform.SetParent(go.transform, false);
        var hart = (RectTransform)ha.transform;
        hart.anchorMin = Vector2.zero; hart.anchorMax = Vector2.one;
        hart.offsetMin = new Vector2(7f, 0f); hart.offsetMax = new Vector2(-7f, 0f);

        var handle = MakeImage(ha.transform, "Handle", teksTerang, Vector2.zero, new Vector2(14f, 0f));
        handle.raycastTarget = true;
        var hrt = (RectTransform)handle.transform;
        hrt.anchorMin = new Vector2(0f, 0f); hrt.anchorMax = new Vector2(0f, 1f);
        hrt.sizeDelta = new Vector2(14f, 0f);

        var s = go.GetComponent<Slider>();
        s.fillRect = frt;
        s.handleRect = hrt;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.wholeNumbers = false;
        s.SetValueWithoutNotify(nilaiAwal);
        s.onValueChanged.AddListener(onChange);
        return s;
    }

    static Image Swatch(Transform parent, Vector2 pos, Color c)
    {
        var im = MakeImage(parent, "Swatch", c, pos, new Vector2(16f, 16f));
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

    static TextMeshProUGUI MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick, bool utama)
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

        return MakeText(img.transform, "Label", label, 19f, Vector2.zero, new Vector2(224f, 40f),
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