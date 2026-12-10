using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Tangga antara map utama dan ruang bawah tanah.
// Tahan [E] dekat tangga -> layar hitam ~2 detik + suara langkah -> pindah.
public class StairTeleport : MonoBehaviour
{
    public Transform tujuan;               // titik muncul di sisi lain
    public bool menujuBawahTanah = true;   // true = tangga turun, false = tangga naik
    public string nama = "tangga";
    public float radius = 1.3f;
    public float tahanDetik = 0.4f;

    [Header("Layar loading")]
    public float durasiLoading = 2f;       // total layar hitam (detik)
    public float lamaFadeGelap = 0.3f;
    public float lamaFadeTerang = 0.4f;
    public string suaraLangkah = "sfx_langkah_tangga";
    [Range(0f, 1f)] public float volumeLangkah = 0.9f;

    // Dipakai EntityAI nanti agar tahu pemain sedang di bawah tanah
    public static bool PlayerDiBawahTanah;
    public static bool SedangPindah;

    static Image layar;

    PlayerController pemain;
    float progres, cooldownSampai;

    void Awake()
    {
        SedangPindah = false;
        PlayerDiBawahTanah = false;
    }

    void Update()
    {
        if (SedangPindah) return;
        if (Time.unscaledTime < cooldownSampai) return;
        if (pemain == null) pemain = FindFirstObjectByType<PlayerController>();
        if (pemain == null || tujuan == null) return;

        float jarak = Vector2.Distance(pemain.transform.position, transform.position);
        var kb = Keyboard.current;
        if (jarak > radius || kb == null)
        {
            progres = 0f;
            return;
        }

        if (kb.eKey.isPressed)
        {
            progres += Time.deltaTime;
            NightHUD.Prompt("Tahan [E] " + nama, progres / tahanDetik);
            if (progres >= tahanDetik)
            {
                progres = 0f;
                StartCoroutine(Pindah());
            }
        }
        else
        {
            progres = 0f;
            NightHUD.Prompt("Tahan [E] " + nama, 0f);
        }
    }

    IEnumerator Pindah()
    {
        SedangPindah = true;
        float skalaAwal = Time.timeScale > 0f ? Time.timeScale : 1f;

        pemain.InputLocked = true;
        var rb = pemain.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        BuatLayar();
        AudioManager.Efek(suaraLangkah, volumeLangkah);

        Time.timeScale = 0f;   // dunia berhenti selama layar hitam
        yield return Fade(0f, 1f, lamaFadeGelap);

        // pindahkan pemain saat layar hitam
        Vector3 p = tujuan.position;
        pemain.transform.position = new Vector3(p.x, p.y, pemain.transform.position.z);
        if (rb != null) { rb.position = p; rb.linearVelocity = Vector2.zero; }
        PlayerDiBawahTanah = menujuBawahTanah;

        float sisa = Mathf.Max(0f, durasiLoading - lamaFadeGelap - lamaFadeTerang);
        yield return new WaitForSecondsRealtime(sisa);

        Time.timeScale = skalaAwal;
        yield return Fade(1f, 0f, lamaFadeTerang);

        pemain.InputLocked = false;
        SedangPindah = false;
        cooldownSampai = Time.unscaledTime + 0.8f;   // cegah bolak-balik langsung
    }

    IEnumerator Fade(float dari, float ke, float lama)
    {
        float t = 0f;
        while (t < lama)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(dari, ke, Mathf.Clamp01(t / lama)));
            yield return null;
        }
        SetAlpha(ke);
    }

    static void SetAlpha(float a)
    {
        if (layar != null) layar.color = new Color(0f, 0f, 0f, a);
    }

    static void BuatLayar()
    {
        if (layar != null) return;
        var go = new GameObject("LayarLoading");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;

        var img = new GameObject("Hitam");
        img.transform.SetParent(go.transform, false);
        layar = img.AddComponent<Image>();
        layar.color = new Color(0f, 0f, 0f, 0f);
        layar.raycastTarget = false;
        var rt = layar.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.5f, 1f, 0.5f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, radius);
        if (tujuan != null) Gizmos.DrawLine(transform.position, tujuan.position);
    }
}