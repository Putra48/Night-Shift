using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// Splash screen: judul menyala berkedip dengan glow, tagline muncul pelan, prompt berkedip,
// tepi layar gelap, lalu fade-out ke scene berikutnya.
public class SplashScreen : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public TMP_Text promptText;
    public string nextScene = "MainMenu";
    public float fadeInTime = 1.5f;
    public float fadeOutTime = 0.6f;
    public float blinkSpeed = 2f;

    [Header("Efek")]
    public float titleDelay = 0.9f;      // judul mulai menyala
    public float taglineDelay = 2.3f;    // tagline mulai muncul
    public float taglineFade = 1.2f;
    public float promptDelay = 3.2f;     // prompt mulai tampil
    public float bgZoom = 0.04f;         // latar membesar pelan (4%)
    public float bgZoomTime = 25f;

    [Header("Glow judul")]
    public bool pakaiGlowKode = true;    // false bila glow diatur lewat material di editor
    public Color glowColor = new Color(1f, 0.55f, 0.05f, 1f);   // oranye
    public float glowPower = 0.55f;

    TMP_Text title, tagline;
    RectTransform bgRt;
    Vector2 titlePos;
    Material titleMat;
    float t;
    bool leaving;

    void Start()
    {
        Time.timeScale = 1f;
        Transform root = canvasGroup != null ? canvasGroup.transform : transform;

        title = FindText(root, "Title");
        tagline = FindText(root, "Tagline");
        var bg = root.Find("Background");
        if (bg != null) bgRt = bg as RectTransform;

        if (title != null)
        {
            title.alpha = 0f;
            titlePos = title.rectTransform.anchoredPosition;
            if (pakaiGlowKode) ApplyGlow(title);
        }
        if (tagline != null) tagline.alpha = 0f;
        if (promptText != null) promptText.alpha = 0f;
        if (canvasGroup != null) canvasGroup.alpha = 0f;

        BuildVignette(root);
    }

    static TMP_Text FindText(Transform root, string name)
    {
        var tr = root.Find(name);
        return tr != null ? tr.GetComponent<TMP_Text>() : null;
    }

    // Glow hanya untuk teks ini: pakai salinan material (fontMaterial), bukan material bersama.
    void ApplyGlow(TMP_Text txt)
    {
        ShaderUtilities.GetShaderPropertyIDs();
        titleMat = txt.fontMaterial;
        titleMat.EnableKeyword(ShaderUtilities.Keyword_Glow);
        titleMat.SetColor(ShaderUtilities.ID_GlowColor, glowColor);
        titleMat.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowInner, 0.15f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowOuter, 0.50f);
        titleMat.SetFloat(ShaderUtilities.ID_GlowPower, 0f);   // dinaikkan di Update
        txt.UpdateMeshPadding();                               // ruang ekstra agar glow tidak terpotong
    }

    void BuildVignette(Transform root)
    {
        var go = new GameObject("Vignette", typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(root, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        if (bgRt != null) go.transform.SetSiblingIndex(bgRt.GetSiblingIndex() + 1);

        var g = go.AddComponent<VignetteGraphic>();
        g.raycastTarget = false;
        g.Setup(new Color(0f, 0f, 0.03f, 1f), 0.35f, 0.12f, false);
        g.canvasRenderer.SetAlpha(0.9f);
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;

        // seluruh layar fade-in
        if (!leaving && canvasGroup != null)
            canvasGroup.alpha = fadeInTime > 0f ? Mathf.Clamp01(t / fadeInTime) : 1f;

        // judul: menyala berkedip seperti lampu neon
        if (title != null)
        {
            float a = t - titleDelay;
            float alpha = TitleAlpha(a);
            title.alpha = alpha;
            if (titleMat != null)
                titleMat.SetFloat(ShaderUtilities.ID_GlowPower, glowPower * alpha);

            bool flickering = a >= 0f && a < 0.7f && alpha < 1f;
            title.rectTransform.anchoredPosition = titlePos +
                (flickering ? new Vector2(Random.Range(-3f, 3f), 0f) : Vector2.zero);
        }

        // tagline muncul pelan
        if (tagline != null)
            tagline.alpha = Mathf.Clamp01((t - taglineDelay) / taglineFade) * 0.9f;

        // prompt berkedip pelan
        if (promptText != null && t > promptDelay)
        {
            float k = Mathf.Clamp01((t - promptDelay) / 0.8f);
            float blink = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * blinkSpeed));
            promptText.alpha = k * blink;
        }

        // latar membesar sangat pelan
        if (bgRt != null)
            bgRt.localScale = Vector3.one * (1f + bgZoom * Mathf.Clamp01(t / bgZoomTime));

        if (!leaving && t > 1f && AnyPressed())
            StartCoroutine(Leave());
    }

    static float TitleAlpha(float a)
    {
        if (a < 0f) return 0f;
        if (a < 0.10f) return 0.9f;
        if (a < 0.20f) return 0.05f;
        if (a < 0.30f) return 0.8f;
        if (a < 0.40f) return 0f;
        if (a < 0.55f) return 1f;
        if (a < 0.65f) return 0.2f;
        // setelah menyala: dengung halus dan sesekali redup
        if (Mathf.Repeat(a, 7f) > 6.85f) return 0.35f;
        return 0.92f + 0.08f * Mathf.PerlinNoise(a * 3f, 0f);
    }

    static bool AnyPressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame) return true;
        return false;
    }

    IEnumerator Leave()
    {
        leaving = true;
        float start = canvasGroup != null ? canvasGroup.alpha : 1f;
        for (float e = 0f; e < fadeOutTime; e += Time.unscaledDeltaTime)
        {
            if (canvasGroup != null) canvasGroup.alpha = Mathf.Lerp(start, 0f, e / fadeOutTime);
            yield return null;
        }
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        SceneManager.LoadScene(nextScene);
    }
}