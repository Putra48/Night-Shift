using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Satu zona lampu. Mati = tertutup overlay gelap (GDD: rgba 0,0,0 opacity 94%).
// Atur posisi (pusat) dan Size lewat Inspector / kotak kuning di Scene. Jangan di-scale.
public class LightZone : MonoBehaviour
{
    public enum State { On, Flicker, Off }

    public static readonly List<LightZone> All = new List<LightZone>();
    public static System.Action<LightZone> OnZoneOff;

    public string zoneName = "Zona";
    public Vector2 size = new Vector2(10f, 10f);

    [Header("Panel breaker (Level 3)")]
    [Tooltip("0 = dikontrol semua panel (Level 1 dan 2). 1 = Panel 1 (gudang, utama). 2 = Panel 2 (basement, cadangan).")]
    public int breakerGroup = 0;
    [Tooltip("Centang untuk zona yang gelap sejak awal shift (Area Luar dan Bawah Tanah di Level 3).")]
    public bool mulaiGelap = false;

    [Header("Kegelapan zona mati")]
    [Range(0f, 1f)] public float darkAlphaEkonomi = 0.55f;
    [Range(0f, 1f)] public float darkAlphaSurvival = 0.94f;   // GDD: 94%
    public int overlayOrder = 4000;

    [Header("Suara")]
    public bool suaraKedip = true;                       // suara saat lampu mulai berkedip
    public string namaSuaraKedip = "sfx_lampu_kedip";    // boleh tertulis dengan .mp3, akan dibersihkan
    [Tooltip("Centang kalau klipnya pendek (satu 'tak'), supaya bunyi tiap lampu menggelap saat berkedip.")]
    public bool suaraTiapKedip = false;
    [Tooltip("Makin besar, makin jauh zona masih terdengar. Di luar jarak ini suara tetap pelan, tidak hilang.")]
    public float jarakSuara = 40f;
    [Tooltip("Tampilkan pesan di Console tiap suara kedip dipanggil (untuk mencari masalah). Matikan sebelum export.")]
    public bool logSuara = true;

    [Header("Tes cepat (saat Play)")]
    public bool testOff;   // centang = matikan, hapus centang = nyalakan (tanpa berkedip, jadi tanpa suara kedip)

    public State Current { get; private set; }

    SpriteRenderer overlay;
    float flickerLeft, flickerTick;
    bool flickerDark, flickerThenOff, lastTest;
    static Sprite white;
    static float suaraTerakhir = -10f;   // jeda bersama, supaya breaker trip (banyak zona) tidak menumpuk suara

    float DarkAlpha
    {
        get { return GameSession.Mode == "Survival" ? darkAlphaSurvival : darkAlphaEkonomi; }
    }

    // Apakah panel dengan nomor ini boleh menyalakan zona ini?
    // panel 0 (skrip lama tanpa grup) = semua zona, jadi Level 1 dan 2 tidak berubah.
    public bool DikendalikanPanel(int panel)
    {
        return panel == 0 || breakerGroup == 0 || breakerGroup == panel;
    }

    void Awake()
    {
        All.Add(this);
        Current = State.On;
        BuildOverlay();
    }

    void Start()
    {
        // Level 3: Area Luar dan Bawah Tanah gelap sejak awal (tanpa memicu pesan "lampu mati").
        // Level dibaca juga dari nama scene, supaya tetap benar kalau Play langsung dari scene.
        bool level3 = GameSession.Level >= 3 ||
                      SceneManager.GetActiveScene().name.StartsWith("Level3");
        if (mulaiGelap && level3) Current = State.Off;
    }

    void OnDestroy()
    {
        All.Remove(this);
    }

    void BuildOverlay()
    {
        if (white == null)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            white = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        var go = new GameObject("Gelap");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;
        overlay = go.AddComponent<SpriteRenderer>();
        overlay.sprite = white;
        overlay.color = new Color(0f, 0f, 0f, 0f);
        overlay.sortingOrder = overlayOrder;
        overlay.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
    }

    // Suara lampu kedip: makin dekat dari kamera makin keras, tapi tidak pernah hilang total.
    // Memakai AudioManager.Efek (cara yang sama dengan tes di AudioManager).
    void MainkanSuaraKedip()
    {
        if (!suaraKedip) return;
        if (Time.unscaledTime - suaraTerakhir < 0.4f) return;

        string nama = string.IsNullOrEmpty(namaSuaraKedip) ? "sfx_lampu_kedip"
                                                           : namaSuaraKedip.Replace(".mp3", "").Replace(".wav", "").Trim();
        if (nama.Length == 0) nama = "sfx_lampu_kedip";

        suaraTerakhir = Time.unscaledTime;

        float v = 0.9f;
        var cam = Camera.main;
        float d = 0f;
        if (cam != null)
        {
            d = Vector2.Distance(cam.transform.position, transform.position);
            float k = Mathf.Clamp01(1f - d / Mathf.Max(1f, jarakSuara));
            v = Mathf.Lerp(0.25f, 1f, k * k);   // minimal 25%, jadi selalu terdengar
        }

        if (logSuara)
            Debug.Log("[LampuKedip] zona=" + zoneName + " klip=" + nama + " jarak=" + d.ToString("0.0") + " volume=" + v.ToString("0.00"));

        AudioManager.Efek(nama, v);
    }

    // ---------- API ----------

    public void StartFlicker(float seconds, bool thenOff)
    {
        if (Current != State.On) return;
        Current = State.Flicker;
        flickerLeft = seconds;
        flickerTick = 0f;
        flickerDark = false;
        flickerThenOff = thenOff;
        MainkanSuaraKedip();
    }

    public void TurnOff()
    {
        bool was = Current == State.Off;
        Current = State.Off;
        if (!was && OnZoneOff != null) OnZoneOff(this);
    }

    public void TurnOn()
    {
        Current = State.On;
    }

    // ---------- Update ----------

    void Update()
    {
        if (overlay == null) return;
        overlay.transform.localScale = new Vector3(size.x, size.y, 1f);

        if (testOff != lastTest)
        {
            lastTest = testOff;
            if (testOff) TurnOff(); else TurnOn();
        }

        float a = 0f;
        if (Current == State.Flicker)
        {
            flickerLeft -= Time.deltaTime;
            flickerTick -= Time.deltaTime;
            if (flickerTick <= 0f)
            {
                flickerDark = !flickerDark;
                flickerTick = Random.Range(0.08f, 0.3f);
                if (flickerDark && suaraTiapKedip) MainkanSuaraKedip();
            }
            a = flickerDark ? DarkAlpha : 0f;

            if (flickerLeft <= 0f)
            {
                if (flickerThenOff) TurnOff(); else TurnOn();
            }
        }

        if (Current == State.Off) a = DarkAlpha;
        else if (Current == State.On) a = 0f;

        overlay.color = new Color(0f, 0f, 0f, a);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
#if UNITY_EDITOR
        string grup = breakerGroup == 0 ? "" : "  [P" + breakerGroup + "]";
        UnityEditor.Handles.Label(transform.position, zoneName + grup);
#endif
    }
}