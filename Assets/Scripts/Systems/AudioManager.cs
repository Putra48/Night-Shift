using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pengelola suara: BGM otomatis per scene + BGM per fase (Level 1-3) + efek suara + volume yang disimpan.
// File suara tetap di Assets/Audio. Daftar klipnya diisi di prefab "AudioManager" (Assets/Resources).
public class AudioManager : MonoBehaviour
{
    static AudioManager I;

    [Header("Seret semua file suara ke sini (nama klip = nama file)")]
    public AudioClip[] klip;

    [Header("Musik per fase (isi nama klip)")]
    public string musikNormalL12 = "bgm_L1_L2_Normal";   // Level 1 dan 2, fase Normal
    public string musikNormal = "bgm_level3_jam10";      // Level 3 saja, fase Normal (22.00 - 00.00)
    public string musikSuspicious = "bgm_Suspicious";    // semua level: 00.00 - 02.00
    public string musikDangerous = "bgm_Suspicious";     // semua level: 02.00 - 04.00
    public string musikCritical = "bgm_bahaya";          // semua level: 04.00 - 05.30
    public string musikFinal = "bgm_bahaya";             // semua level: 05.30 - 06.00

    [Header("Penyesuaian volume lagu (0-1, dikalikan ke volume Musik di Pengaturan)")]
    [Range(0f, 1f)] public float gainNormalL12 = 0.30f;  // lagu fase Normal Level 1 dan 2. Terlalu keras: kecilkan (misalnya 0.3)

    AudioSource bgm, sfx;
    string musikSekarang = "";
    float fadeLevel = 0f;
    float gainSekarang = 1f;      // pengali volume untuk lagu yang sedang diputar
    float cekFase;
    Coroutine fade;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    readonly HashSet<string> hilang = new HashSet<string>();

    // ---------- volume (0..1), disimpan di PlayerPrefs ----------
    const string KUtama = "Vol_Utama", KMusik = "Vol_Musik", KEfek = "Vol_Efek";
    static float volUtama = -1f, volMusik = -1f, volEfek = -1f;

    static void MuatVolume()
    {
        if (volUtama >= 0f) return;
        volUtama = PlayerPrefs.GetFloat(KUtama, 1f);
        volMusik = PlayerPrefs.GetFloat(KMusik, 0.7f);
        volEfek = PlayerPrefs.GetFloat(KEfek, 1f);
    }

    // Volume keseluruhan (musik + efek)
    public static float VolumeUtama
    {
        get { MuatVolume(); return volUtama; }
        set { MuatVolume(); volUtama = Mathf.Clamp01(value); PlayerPrefs.SetFloat(KUtama, volUtama); Terapkan(); }
    }

    public static float VolumeMusik
    {
        get { MuatVolume(); return volMusik; }
        set { MuatVolume(); volMusik = Mathf.Clamp01(value); PlayerPrefs.SetFloat(KMusik, volMusik); Terapkan(); }
    }

    public static float VolumeEfek
    {
        get { MuatVolume(); return volEfek; }
        set { MuatVolume(); volEfek = Mathf.Clamp01(value); PlayerPrefs.SetFloat(KEfek, volEfek); Terapkan(); }
    }

    static void Terapkan()
    {
        AudioListener.volume = volUtama;
        if (I != null && I.bgm != null) I.bgm.volume = volMusik * I.fadeLevel * I.gainSekarang;
    }

    // Pengali volume per lagu. Lagu lain = 1 (tidak diubah).
    float GainUntuk(string nama)
    {
        if (!string.IsNullOrEmpty(nama) && nama == musikNormalL12) return gainNormalL12;
        return 1f;
    }

    // ---------- mulai otomatis ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I != null) return;

        // Ambil prefab "AudioManager" dari Assets/Resources (berisi daftar klip).
        var prefab = Resources.Load<GameObject>("AudioManager");
        GameObject go = prefab != null ? Instantiate(prefab) : new GameObject("AudioManager");
        go.name = "AudioManager";
        DontDestroyOnLoad(go);

        I = go.GetComponent<AudioManager>();
        if (I == null) I = go.AddComponent<AudioManager>();
        if (prefab == null)
            Debug.LogWarning("[Audio] prefab Assets/Resources/AudioManager belum dibuat. Suara tidak akan bunyi.");

        SceneManager.sceneLoaded -= SaatSceneBaru;
        SceneManager.sceneLoaded += SaatSceneBaru;
        I.GantiMusik(MusikUntukScene(SceneManager.GetActiveScene().name));
    }

    static void SaatSceneBaru(Scene s, LoadSceneMode m)
    {
        if (I != null) I.GantiMusik(MusikUntukScene(s.name));
    }

    // true hanya untuk scene permainan (Level1_..., Level2_..., Level3_...), bukan LevelSelect
    static bool SceneGameplay(string scene)
    {
        return scene.Length > 5 && scene.StartsWith("Level") && char.IsDigit(scene[5]);
    }

    // Musik tiap scene. Level 1-3 mengikuti fase jam game. Kalau filenya belum ada, scene itu hening.
    static string MusikUntukScene(string scene)
    {
        if (scene == "MainMenu" || scene == "ModeSelect" || scene == "LevelSelect") return "bgm_menu";
        if (SceneGameplay(scene)) return I != null ? I.MusikSesuaiFase(scene) : "";
        return "";   // Splash dan lainnya: tanpa musik
    }

    // Musik sesuai fase jam game (GDD: Normal / Suspicious / Dangerous / Critical / Final)
    string MusikSesuaiFase(string scene)
    {
        string normal = scene.StartsWith("Level3") ? musikNormal : musikNormalL12;
        string pilihan = normal;
        var clock = ShiftClock.I;
        if (clock != null)
        {
            switch (clock.Phase)
            {
                case "SUSPICIOUS": pilihan = musikSuspicious; break;
                case "DANGEROUS":  pilihan = musikDangerous; break;
                case "CRITICAL":   pilihan = musikCritical; break;
                case "FINAL":      pilihan = musikFinal; break;
            }
        }
        // kalau klip fase itu belum dipasang, pakai musik fase Normal
        if (pilihan != normal && Ambil(pilihan, false) == null) pilihan = normal;
        return pilihan;
    }

    void Awake()
    {
        MuatVolume();
        bgm = gameObject.AddComponent<AudioSource>();
        bgm.playOnAwake = false; bgm.loop = true; bgm.spatialBlend = 0f;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false; sfx.loop = false; sfx.spatialBlend = 0f;
        AudioListener.volume = volUtama;
        bgm.volume = 0f;
    }

    void Update()
    {
        cekFase -= Time.unscaledDeltaTime;
        if (cekFase > 0f) return;
        cekFase = 0.5f;

        string scene = SceneManager.GetActiveScene().name;
        if (SceneGameplay(scene))
            GantiMusik(MusikSesuaiFase(scene));
    }

    // ---------- musik ----------
    public static void Musik(string nama)
    {
        if (I != null) I.GantiMusik(nama);
    }

    void GantiMusik(string nama)
    {
        if (nama == musikSekarang) return;   // sudah main, jangan diulang dari awal
        musikSekarang = nama;
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(FadeGanti(nama));
    }

    IEnumerator FadeGanti(string nama)
    {
        while (fadeLevel > 0f)
        {
            fadeLevel = Mathf.MoveTowards(fadeLevel, 0f, Time.unscaledDeltaTime / 0.8f);
            bgm.volume = volMusik * fadeLevel * gainSekarang;
            yield return null;
        }
        bgm.Stop();
        gainSekarang = GainUntuk(nama);      // pengali lagu baru, dipasang saat volume masih 0

        AudioClip c = string.IsNullOrEmpty(nama) ? null : Ambil(nama, false);
        if (c == null)
        {
            if (!string.IsNullOrEmpty(nama))
                Debug.LogWarning("[Audio] musik '" + nama + "' tidak ada di daftar Klip prefab.");
            yield break;
        }

        bgm.clip = c;
        bgm.loop = true;
        bgm.Play();
        while (fadeLevel < 1f)
        {
            fadeLevel = Mathf.MoveTowards(fadeLevel, 1f, Time.unscaledDeltaTime / 1.5f);
            bgm.volume = volMusik * fadeLevel * gainSekarang;
            yield return null;
        }
    }

    // ---------- efek suara ----------
    // Suara biasa (tanpa posisi), misalnya klik atau alarm.
    public static void Efek(string nama, float volume = 1f)
    {
        if (I == null) return;
        AudioClip c = I.Ambil(nama, true);
        if (c != null) I.sfx.PlayOneShot(c, volume * volEfek);
    }

    // Suara di suatu tempat: makin jauh dari kamera makin pelan.
    // minimum (0..1) = batas bawah volume supaya suara penting tetap terdengar dari jauh.
    public static void EfekDi(string nama, Vector3 posisi, float jarakMaks = 12f, float volume = 1f, float minimum = 0f)
    {
        if (I == null) return;
        float v = volume;
        var cam = Camera.main;
        if (cam != null)
        {
            float d = Vector2.Distance(cam.transform.position, posisi);
            v *= Mathf.Clamp01(1f - d / jarakMaks);
            v *= v;
            v = Mathf.Max(v, volume * minimum);
        }
        if (v > 0.01f) Efek(nama, v);
    }

    // ---------- mencari klip menurut nama ----------
    AudioClip Ambil(string nama, bool peringatan)
    {
        AudioClip c;
        if (cache.TryGetValue(nama, out c)) return c;

        if (klip != null)
            for (int i = 0; i < klip.Length; i++)
                if (klip[i] != null && klip[i].name == nama) { c = klip[i]; break; }

        if (c == null && peringatan && hilang.Add(nama))
            Debug.LogWarning("[Audio] klip '" + nama + "' tidak ada di daftar Klip prefab AudioManager.");
        cache[nama] = c;
        return c;
    }

    [ContextMenu("Tes: suara lampu kedip")]
    void TesLampu() { Efek("sfx_lampu_kedip"); }

    [ContextMenu("Tes: suara pintu")]
    void TesPintu() { Efek("sfx_pintu_buka"); }

    [ContextMenu("Tes: entity muncul")]
    void TesEntityMuncul() { Efek("sfx_entity_muncul"); }

    [ContextMenu("Tes: entity stalk")]
    void TesEntityStalk() { Efek("sfx_entity_stalk"); }
}