using System.Collections.Generic;
using UnityEngine;

// Satu zona lampu. Mati = tertutup overlay gelap (GDD: rgba 0,0,0 opacity 94%).
// Atur posisi (pusat) dan Size lewat Inspector / kotak kuning di Scene. Jangan di-scale.
// T4: lubang "RevealLingkaran" di sekitar pemain dimatikan. Hanya kerucut senter (RevealKerucut) yang membuka kegelapan.
public class LightZone : MonoBehaviour
{
    public enum State { On, Flicker, Off }

    public static readonly List<LightZone> All = new List<LightZone>();
    public static System.Action<LightZone> OnZoneOff;

    public string zoneName = "Zona";
    public Vector2 size = new Vector2(10f, 10f);

    [Header("Kegelapan zona mati")]
    [Range(0f, 1f)] public float darkAlphaEkonomi = 0.55f;
    [Range(0f, 1f)] public float darkAlphaSurvival = 0.94f;   // GDD: 94%
    public int overlayOrder = 4000;

    [Header("Tes cepat (saat Play)")]
    public bool testOff;   // centang = matikan, hapus centang = nyalakan

    public State Current { get; private set; }

    SpriteRenderer overlay;
    float flickerLeft, flickerTick;
    bool flickerDark, flickerThenOff, lastTest;
    static Sprite white;

    // ---- Matikan lubang lingkaran di sekitar pemain ----
    static SpriteMask[] circleMasks = new SpriteMask[0];
    static float nextMaskScan;

    static void KillCircleMask()
    {
        if (Time.unscaledTime >= nextMaskScan)
        {
            nextMaskScan = Time.unscaledTime + 0.5f;
            var all = FindObjectsByType<SpriteMask>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var list = new List<SpriteMask>();
            foreach (var m in all)
                if (m.name.Contains("Lingkaran")) list.Add(m);
            circleMasks = list.ToArray();
        }

        foreach (var m in circleMasks)
            if (m != null && m.enabled) m.enabled = false;
    }

    float DarkAlpha
    {
        get { return GameSession.Mode == "Survival" ? darkAlphaSurvival : darkAlphaEkonomi; }
    }

    void Awake()
    {
        All.Add(this);
        Current = State.On;
        BuildOverlay();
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

    // ---------- API ----------

    public void StartFlicker(float seconds, bool thenOff)
    {
        if (Current != State.On) return;
        Current = State.Flicker;
        flickerLeft = seconds;
        flickerTick = 0f;
        flickerDark = false;
        flickerThenOff = thenOff;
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

    // Dijalankan setelah semua Update, jadi menang atas skrip yang menyalakan mask lingkaran
    void LateUpdate()
    {
        KillCircleMask();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position, zoneName);
#endif
    }
}