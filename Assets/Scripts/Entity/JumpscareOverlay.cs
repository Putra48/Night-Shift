using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Jumpscare saat entity menyentuh pemain: 24 frame (30 fps = 0,8 detik) menutupi layar + suara sfx_jumpscare.
// Frame dan suara: Assets/Resources/Jumpscare/ (jumpscare_00.png ... jumpscare_23.png, sfx_jumpscare.mp3)
// Dipanggil dari EntityAI.Contact(). Tidak perlu dipasang di scene.
public class JumpscareOverlay : MonoBehaviour
{
    public static float fps = 30f;
    public static float cooldown = 5f;                 // jeda minimal antar jumpscare (detik)
    public static string namaSuara = "sfx_jumpscare";

    // ===== Potong suara: detik di dalam file sfx_jumpscare.mp3 =====
    // Lama suara yang terdengar = suaraSelesai - suaraMulai
    public static float suaraMulai = 0.10f;            // mulai dari detik ke berapa
    public static float suaraSelesai = 3.0f;           // berhenti di detik ke berapa (0 = sampai file habis)
    public static float suaraFadeOut = 0.6f;           // lama suara memudar di akhir (detik)

    // Gambar ditunda sekian detik setelah suara mulai. 0 = bersamaan.
    public static float tundaGambar = 0f;

    static Texture2D[] frames;
    static float terakhir = -999f;
    static bool sedang;

    RawImage raw;
    Canvas cv;
    bool modeSuara;       // true = objek ini hanya memutar suara
    AudioClip clip;

    // Lama jumpscare sampai layar kembali (detik). Dipakai untuk menahan layar hasil shift.
    public static float Durasi
    {
        get
        {
            Muat();
            float n = (frames != null && frames.Length > 0) ? frames.Length : 24;
            return tundaGambar + n / fps + 0.2f;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    // Muat frame saat masuk scene level (bukan di menu), supaya tidak tersendat saat jumpscare pertama
    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        sedang = false;
        terakhir = -999f;
        string n = s.name;
        if (n.Length > 5 && n.StartsWith("Level") && char.IsDigit(n[5])) Muat();
    }

    public static void Muat()
    {
        if (frames != null && frames.Length > 0) return;
        var t = Resources.LoadAll<Texture2D>("Jumpscare");
        Array.Sort(t, (a, b) => string.CompareOrdinal(a.name, b.name));
        for (int i = 0; i < t.Length; i++)
        {
            t[i].filterMode = FilterMode.Bilinear;
            t[i].wrapMode = TextureWrapMode.Clamp;
        }
        frames = t;
    }

    // true = jumpscare benar-benar diputar
    public static bool Mainkan()
    {
        if (sedang) return false;
        if (Time.unscaledTime - terakhir < cooldown) return false;

        Muat();
        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning("[Jumpscare] frame tidak ada di Assets/Resources/Jumpscare.");
            return false;
        }

        terakhir = Time.unscaledTime;
        sedang = true;
        PutarSuara();
        new GameObject("Jumpscare").AddComponent<JumpscareOverlay>();
        return true;
    }

    // ================= Suara (dipotong sesuai suaraMulai / suaraSelesai) =================

    static void PutarSuara()
    {
        var c = Resources.Load<AudioClip>("Jumpscare/" + namaSuara);
        if (c == null)
        {
            // file suara tidak ada di Resources/Jumpscare: pakai klip dari AudioManager (utuh)
            AudioManager.Efek(namaSuara, 1f);
            return;
        }
        var host = new GameObject("JumpscareSuara").AddComponent<JumpscareOverlay>();
        host.modeSuara = true;
        host.clip = c;
    }

    // Volume mengikuti pengaturan Volume Utama x Efek Suara
    static float VolumeEfek()
    {
        return Baca("VolumeUtama", "Vol_Utama") * Baca("VolumeEfek", "Vol_Efek");
    }

    static float Baca(string nama, string kunciPrefs)
    {
        const BindingFlags f = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var p = typeof(AudioManager).GetProperty(nama, f);
        if (p != null && p.PropertyType == typeof(float)) return (float)p.GetValue(null, null);
        var fd = typeof(AudioManager).GetField(nama, f);
        if (fd != null && fd.FieldType == typeof(float)) return (float)fd.GetValue(null);
        return PlayerPrefs.GetFloat(kunciPrefs, 1f);
    }

    IEnumerator PutarSuaraCo()
    {
        float mulai = Mathf.Clamp(suaraMulai, 0f, Mathf.Max(0f, clip.length - 0.1f));
        float akhir = (suaraSelesai <= 0f || suaraSelesai > clip.length) ? clip.length : suaraSelesai;
        float lama = Mathf.Max(0.1f, akhir - mulai);
        float fade = Mathf.Clamp(suaraFadeOut, 0f, lama);
        float vol = Mathf.Clamp01(VolumeEfek());

        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        src.clip = clip;
        src.volume = vol;
        src.time = mulai;
        src.Play();

        float t = 0f;
        while (t < lama)
        {
            float sisa = lama - t;
            src.volume = (fade > 0f && sisa < fade) ? vol * (sisa / fade) : vol;
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        src.Stop();
        Destroy(gameObject);
    }

    // ================= Gambar =================

    void Start()
    {
        if (modeSuara)
        {
            StartCoroutine(PutarSuaraCo());
            return;
        }

        cv = gameObject.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 32000;             // paling depan, di atas menu jeda dan layar hasil

        // latar hitam penuh
        var bgGo = new GameObject("Hitam", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(transform, false);
        var bgRt = (RectTransform)bgGo.transform;
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bg = bgGo.GetComponent<Image>();
        bg.color = Color.black;
        bg.raycastTarget = false;

        // gambar jumpscare, rasio 16:9, menutupi layar
        var rawGo = new GameObject("Frame", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        rawGo.transform.SetParent(transform, false);
        raw = rawGo.GetComponent<RawImage>();
        raw.raycastTarget = false;
        raw.texture = frames[0];
        var fit = rawGo.GetComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;

        StartCoroutine(Putar());
    }

    IEnumerator Putar()
    {
        // tunda gambar supaya suara sempat mulai
        if (tundaGambar > 0f)
        {
            cv.enabled = false;
            yield return new WaitForSecondsRealtime(tundaGambar);
            cv.enabled = true;
        }

        int n = frames.Length;
        float total = n / fps;
        float t = 0f;
        while (t < total)
        {
            int i = Mathf.Min(n - 1, (int)(t * fps));
            raw.texture = frames[i];
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        raw.texture = frames[n - 1];                  // frame terakhir hampir hitam
        yield return new WaitForSecondsRealtime(0.2f);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (!modeSuara) sedang = false;
    }
}