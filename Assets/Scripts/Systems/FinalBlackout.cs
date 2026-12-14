using UnityEngine;
using UnityEngine.SceneManagement;

// Blackout fase Final (GDD 3.5 Kondisi 3 dan R19): selama 05.30-06.00 seluruh map padam berkala.
// Jeda 12-18 dtk, padam 8-12 dtk, didahului kedipan singkat. Hanya Level 2 dan 3 (Level 1 tanpa blackout).
// Dibuat otomatis tiap scene level dimuat. Tidak mengubah status LightZone: tidak memunculkan tugas reset breaker
// dan tidak menambah kehadiran entity. Kerucut senter tetap membuka kegelapan (SpriteMask).
public class FinalBlackout : MonoBehaviour
{
    // true selama seluruh map benar-benar gelap (dipakai EntityAI supaya entity tidak melambat di "zona terang")
    public static bool Aktif { get; private set; }

    [Header("Jadwal (GDD: tiap 12-18 dtk, padam 8-12 dtk)")]
    public Vector2 jedaAntar = new Vector2(12f, 18f);
    public Vector2 lamaPadam = new Vector2(8f, 12f);
    public float awalFinal = 4f;            // detik setelah Final mulai sebelum padam pertama
    public float lamaKedipAwal = 0.8f;
    public float lamaKedipAkhir = 0.5f;

    [Header("Kegelapan")]
    [Range(0f, 1f)] public float gelapSurvival = 0.94f;
    [Range(0f, 1f)] public float gelapEkonomi = 0.75f;
    public int overlayOrder = 4001;

    [Header("Suara dan teks")]
    public bool suara = true;
    public bool teks = true;

    [Header("Tes cepat (saat Play)")]
    public bool testPadam;                  // centang = padam terus, hapus centang = normal

    enum Tahap { Tunggu, KedipMasuk, Padam, KedipKeluar }
    Tahap tahap = Tahap.Tunggu;
    float sisa, kedipTick;
    bool kedipGelap, sudahTeks;
    SpriteRenderer overlay;
    Camera cam;
    static Sprite putih;

    float Gelap { get { return GameSession.Mode == "Survival" ? gelapSurvival : gelapEkonomi; } }

    // ================= Pembuatan otomatis =================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TrySpawn();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { TrySpawn(); }

    // Level dari nama scene (Level3_Survival -> 3), supaya benar walau scene dimainkan langsung dari editor
    static int HitungLevel()
    {
        string n = SceneManager.GetActiveScene().name;
        if (n.Length > 5 && n.StartsWith("Level") && char.IsDigit(n[5])) return n[5] - '0';
        return GameSession.Level;
    }

    static void TrySpawn()
    {
        if (FindFirstObjectByType<ShiftClock>() == null) return;
        if (FindFirstObjectByType<LightZone>() == null) return;
        if (FindFirstObjectByType<FinalBlackout>() != null) return;
        if (HitungLevel() < 2) return;
        new GameObject("FinalBlackout").AddComponent<FinalBlackout>();
    }

    void Awake()
    {
        Aktif = false;
        sisa = awalFinal;
        BuatOverlay();
    }

    void OnDestroy() { Aktif = false; }

    void BuatOverlay()
    {
        if (putih == null)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            putih = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        var go = new GameObject("Gelap");
        go.transform.SetParent(transform, false);
        go.transform.localScale = new Vector3(400f, 400f, 1f);
        overlay = go.AddComponent<SpriteRenderer>();
        overlay.sprite = putih;
        overlay.color = new Color(0f, 0f, 0f, 0f);
        overlay.sortingOrder = overlayOrder;
        overlay.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;   // kerucut senter tetap membuka gelap
    }

    // ================= Update =================

    void Update()
    {
        var clock = ShiftClock.I;

        if (testPadam)
        {
            Aktif = true;
            Terapkan(Gelap);
            return;
        }

        bool final = clock != null && !clock.Finished && !ShiftResult.Ended && clock.Phase == "FINAL";
        if (!final)
        {
            tahap = Tahap.Tunggu;
            sisa = awalFinal;
            Aktif = false;
            Terapkan(0f);
            return;
        }

        float dt = Time.deltaTime * Mathf.Max(0.01f, clock.speedMultiplier);
        sisa -= dt;
        float a = 0f;

        switch (tahap)
        {
            case Tahap.Tunggu:
                if (sisa <= 0f)
                {
                    tahap = Tahap.KedipMasuk;
                    sisa = lamaKedipAwal;
                    kedipTick = 0f;
                    MulaiPadam();
                }
                break;

            case Tahap.KedipMasuk:
                a = Kedip();
                if (sisa <= 0f)
                {
                    tahap = Tahap.Padam;
                    sisa = Random.Range(lamaPadam.x, lamaPadam.y);
                }
                break;

            case Tahap.Padam:
                a = Gelap;
                if (sisa <= 0f)
                {
                    tahap = Tahap.KedipKeluar;
                    sisa = lamaKedipAkhir;
                    kedipTick = 0f;
                }
                break;

            case Tahap.KedipKeluar:
                a = Kedip();
                if (sisa <= 0f)
                {
                    tahap = Tahap.Tunggu;
                    sisa = Random.Range(jedaAntar.x, jedaAntar.y);
                }
                break;
        }

        Aktif = tahap == Tahap.Padam;
        Terapkan(a);
    }

    float Kedip()
    {
        kedipTick -= Time.deltaTime;
        if (kedipTick <= 0f)
        {
            kedipGelap = !kedipGelap;
            kedipTick = Random.Range(0.05f, 0.16f);
        }
        return kedipGelap ? Gelap : 0f;
    }

    void MulaiPadam()
    {
        if (suara) AudioManager.Efek("sfx_lampu_kedip", 0.9f);
        if (teks && !sudahTeks)
        {
            sudahTeks = true;
            NightHUD.Say("Listrik padam! Bertahan sampai pagi.", 4f);
        }
    }

    void Terapkan(float a)
    {
        if (overlay == null) return;
        overlay.color = new Color(0f, 0f, 0f, a);
    }

    // Overlay mengikuti kamera supaya selalu menutupi seluruh layar
    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            var p = cam.transform.position;
            transform.position = new Vector3(p.x, p.y, 0f);
        }
    }

    [ContextMenu("Tes: padam sekarang")]
    void TesPadam() { testPadam = !testPadam; }
}