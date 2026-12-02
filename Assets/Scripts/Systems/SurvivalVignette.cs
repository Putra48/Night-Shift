using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Bingkai gelap kiri/kanan/atas/bawah untuk Mode Survival (tanpa tekstur, pakai warna titik).
// Intensitas naik halus mengikuti jam game. Dipasang di Canvas HUD, di belakang elemen HUD.
// Level 2 dan 3 dibuat lebih gelap lewat ApplyLevelPreset().
public class SurvivalVignette : MonoBehaviour
{
    [Header("Bentuk")]
    [Range(0.05f, 0.5f)] public float band = 0.30f;   // lebar bingkai gelap per sisi (bagian dari layar)
    [Range(0f, 1f)] public float maxAlpha = 0.95f;    // gelap maksimal di tepi saat intensitas 100%
    [Range(0f, 0.5f)] public float baseShare = 0.10f; // redup tipis di tengah
    public Color tint = new Color(0.02f, 0.03f, 0.09f, 1f);

    [Header("Intensitas per jam game (menit sejak 22.00)")]
    public float[] minutes = { 0f, 110f, 130f, 240f, 360f, 450f };
    public float[] intensity = { 0.05f, 0.10f, 0.60f, 0.80f, 0.92f, 1.00f };
    public float smooth = 2f;

    [Header("Diagnosis")]
    public bool testMerah = false;   // true = seluruh layar merah polos 50%
    public bool tampilkanLog = true;

    ShiftClock clock;
    VignetteGraphic gfx;
    float current;
    bool lastTest;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        TrySpawn();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) { TrySpawn(); }

    static void TrySpawn()
    {
        if (Object.FindFirstObjectByType<ShiftClock>() == null) return;
        if (GameSession.Mode != "Survival") return;
        if (Object.FindFirstObjectByType<SurvivalVignette>() != null) return;
        new GameObject("SurvivalVignette").AddComponent<SurvivalVignette>();
    }

    // Pengaturan per level. Level 1 memakai nilai asli di atas.
    void ApplyLevelPreset()
    {
        if (GameSession.Level == 2)
        {
            band = 0.40f;
            maxAlpha = 1.00f;
            baseShare = 0.28f;
            intensity = new float[] { 0.08f, 0.20f, 0.55f, 0.80f, 0.95f, 1.00f };
        }
        else if (GameSession.Level >= 3)
        {
            band = 0.45f;
            maxAlpha = 1.00f;
            baseShare = 0.25f;
            intensity = new float[] { 0.25f, 0.45f, 0.90f, 0.97f, 1.00f, 1.00f };
        }
    }

    void Awake()
    {
        ApplyLevelPreset();
        clock = Object.FindFirstObjectByType<ShiftClock>();

        Canvas hudCanvas = null;
        var hud = GameObject.Find("HUD");
        if (hud != null)
        {
            hudCanvas = hud.GetComponentInChildren<Canvas>(true);
            if (hudCanvas == null) hudCanvas = hud.GetComponentInParent<Canvas>();
        }
        if (hudCanvas != null) hudCanvas = hudCanvas.rootCanvas;

        Transform parent;
        if (hudCanvas != null) parent = hudCanvas.transform;
        else
        {
            var c = gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 100;
            parent = transform;
        }

        var go = new GameObject("VignetteMesh", typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        go.transform.SetAsFirstSibling();               // di belakang semua elemen HUD

        gfx = go.AddComponent<VignetteGraphic>();
        gfx.raycastTarget = false;
        gfx.Setup(tint, band, baseShare, testMerah);

        current = Target();
        Apply();

        if (tampilkanLog)
            Debug.Log("[Vignette] mesh dibuat. Level=" + GameSession.Level +
                      " HUD=" + (hudCanvas != null) +
                      " rect=" + rt.rect.width + "x" + rt.rect.height);
    }

    void LateUpdate()
    {
        float t = Target();
        current = Mathf.Lerp(current, t, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        Apply();

        if (tampilkanLog && Time.frameCount % 240 == 0)
            Debug.Log("[Vignette] intensitas=" + current.ToString("F2") +
                      " menit=" + (clock != null ? clock.GameMinutes : -1f).ToString("F0"));
    }

    void OnDestroy()
    {
        if (gfx != null) Destroy(gfx.gameObject);
    }

    void Apply()
    {
        if (gfx == null) return;
        if (testMerah != lastTest)
        {
            lastTest = testMerah;
            gfx.Setup(tint, band, baseShare, testMerah);
        }
        float a = testMerah ? 0.5f : Mathf.Clamp01(current) * maxAlpha;
        gfx.canvasRenderer.SetAlpha(a);
    }

    float Target()
    {
        if (clock == null) return intensity[intensity.Length - 1];
        float m = clock.GameMinutes;
        if (m <= minutes[0]) return intensity[0];
        for (int i = 1; i < minutes.Length; i++)
        {
            if (m <= minutes[i])
            {
                float k = Mathf.InverseLerp(minutes[i - 1], minutes[i], m);
                return Mathf.Lerp(intensity[i - 1], intensity[i], k);
            }
        }
        return intensity[intensity.Length - 1];
    }
}

// Elemen UI yang menggambar bingkai gelap dengan gradasi (tepi pekat -> tengah transparan).
public class VignetteGraphic : MaskableGraphic
{
    Color tintC = new Color(0.02f, 0.03f, 0.09f, 1f);
    float bandF = 0.30f;
    float baseF = 0.10f;
    bool test;

    public void Setup(Color tint, float band, float baseShare, bool testMode)
    {
        tintC = tint; bandF = band; baseF = baseShare; test = testMode;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float mx = r.width * bandF;
        float my = r.height * bandF;

        Color baseCol = test ? new Color(1f, 0f, 0f, 1f) : tintC;

        // 3 lingkaran titik: luar (alpha 1), tengah, dalam (alpha rendah)
        float aOuter = 1f;
        float aMid = Mathf.Lerp(baseF, 1f, 0.40f);
        float aInner = baseF;
        if (test) { aOuter = 1f; aMid = 1f; aInner = 1f; }

        AddRing(vh, r, 0f, 0f, baseCol, aOuter);   // indeks 0-3
        AddRing(vh, r, mx * 0.5f, my * 0.5f, baseCol, aMid);     // indeks 4-7
        AddRing(vh, r, mx, my, baseCol, aInner);   // indeks 8-11

        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            AddQuad(vh, i, j, 4 + j, 4 + i);        // luar -> tengah
            AddQuad(vh, 4 + i, 4 + j, 8 + j, 8 + i);// tengah -> dalam
        }
        // bagian tengah (terang), alpha = aInner
        vh.AddTriangle(8, 9, 10);
        vh.AddTriangle(8, 10, 11);
    }

    static void AddRing(VertexHelper vh, Rect r, float ix, float iy, Color c, float a)
    {
        Color32 col = new Color(c.r, c.g, c.b, a);
        vh.AddVert(new Vector3(r.xMin + ix, r.yMin + iy), col, Vector2.zero); // kiri-bawah
        vh.AddVert(new Vector3(r.xMin + ix, r.yMax - iy), col, Vector2.zero); // kiri-atas
        vh.AddVert(new Vector3(r.xMax - ix, r.yMax - iy), col, Vector2.zero); // kanan-atas
        vh.AddVert(new Vector3(r.xMax - ix, r.yMin + iy), col, Vector2.zero); // kanan-bawah
    }

    static void AddQuad(VertexHelper vh, int a, int b, int c, int d)
    {
        vh.AddTriangle(a, b, c);
        vh.AddTriangle(a, c, d);
    }
}