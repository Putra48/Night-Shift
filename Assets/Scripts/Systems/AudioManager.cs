using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pengelola suara: BGM otomatis per scene + efek suara + volume yang disimpan.
// File suara tetap di Assets/Audio. Daftar klipnya diisi di prefab "AudioManager" (Assets/Resources).
public class AudioManager : MonoBehaviour
{
    static AudioManager I;

    [Header("Seret semua file suara ke sini (nama klip = nama file)")]
    public AudioClip[] klip;

    AudioSource bgm, sfx;
    string musikSekarang = "";
    float fadeLevel = 0f;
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
        if (I != null && I.bgm != null) I.bgm.volume = volMusik * I.fadeLevel;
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

    // Musik yang dipakai tiap scene. Kalau filenya belum ada, scene itu hening.
    static string MusikUntukScene(string scene)
    {
        if (scene == "MainMenu" || scene == "ModeSelect" || scene == "LevelSelect") return "bgm_menu";
        if (scene.StartsWith("Level1")) return "bgm_level1";
        if (scene.StartsWith("Level2")) return "bgm_level2";
        if (scene.StartsWith("Level3")) return "bgm_level3";
        return "";   // Splash dan lainnya: tanpa musik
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
            bgm.volume = volMusik * fadeLevel;
            yield return null;
        }
        bgm.Stop();

        AudioClip c = string.IsNullOrEmpty(nama) ? null : Ambil(nama, false);
        if (c == null) yield break;

        bgm.clip = c;
        bgm.loop = true;
        bgm.Play();
        while (fadeLevel < 1f)
        {
            fadeLevel = Mathf.MoveTowards(fadeLevel, 1f, Time.unscaledDeltaTime / 1.5f);
            bgm.volume = volMusik * fadeLevel;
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
    // minimum = bagian volume yang selalu terdengar walau jauh (0 = bisa hilang, 0.4 = minimal 40%).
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
}