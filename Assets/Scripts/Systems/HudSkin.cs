using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// Tampilan HUD baru (lebih jelas), memakai data dari NightHUD dan PlayerVitals.
// Otomatis aktif di level. F10 = bandingkan HUD baru / lama.
public class HudSkin : MonoBehaviour
{
    public float skala = 0.7f;                 // 1 = normal; naikkan bila ingin lebih besar
    public bool aktif = true;
    static readonly Color PanelBg = new Color(0.04f, 0.05f, 0.08f, 0.90f);
    static readonly Color Orange  = new Color(1f, 0.64f, 0.10f, 1f);
    NightHUD hud;
    RectTransform root;
    readonly List<Graphic> hidden = new List<Graphic>();
    float u;

    // elemen yang diperbarui tiap frame
    TMP_Text clockT, scoreT, phaseT, taskT;
    RectTransform panelB;
    Image fillSenter, fillHp, fillSta;
    TMP_Text lblSenter, lblHp, lblSta;
    TMP_Text slotQ, slotR;
    Image slotQBg, slotRBg;
    float panelW;

    // subtitle
    Image subBg;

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
        var h = Object.FindFirstObjectByType<NightHUD>();
        if (h == null) return;
        if (h.GetComponent<HudSkin>() != null) return;
        h.gameObject.AddComponent<HudSkin>();
    }

    void Start()
    {
        hud = GetComponent<NightHUD>();
        if (hud == null || hud.clockText == null) { enabled = false; return; }

        u = Mathf.Max(24f, hud.clockText.fontSize) * skala;
        Build();
        HideOld();
        StyleSubtitle();
        root.SetAsLastSibling();
        Debug.Log("[HudSkin] aktif. F10 = bandingkan HUD lama/baru. u=" + u);
    }

    // ---------------- membangun ----------------
    void Build()
    {
        var go = new GameObject("HudSkin", typeof(RectTransform));
        go.transform.SetParent(hud.transform, false);
        root = (RectTransform)go.transform;
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero; root.offsetMax = Vector2.zero;

        var font = hud.clockText.font;
        panelW = u * 8.8f;                      // lebih lebar: ruang untuk skor 4-5 digit

        // --- Panel A: jam, skor, fase (kiri atas) ---
        float hA = u * 2.2f;                    // lebih tinggi: Fase tidak menempel ke jam
        var A = Box("PanelA", root, PanelBg);
        Place(A.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
              new Vector2(16, -16), new Vector2(panelW, hA));
        var accent = Box("Aksen", A.transform, Orange);
        accent.rectTransform.anchorMin = new Vector2(0, 0);
        accent.rectTransform.anchorMax = new Vector2(0, 1);
        accent.rectTransform.pivot = new Vector2(0, 0.5f);
        accent.rectTransform.sizeDelta = new Vector2(6, 0);
        accent.rectTransform.anchoredPosition = Vector2.zero;

        clockT = Label("Jam", A.transform, font, u * 1.0f, Color.white, TextAlignmentOptions.Left, true);
        Place(clockT.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
              new Vector2(20, -4), new Vector2(u * 3.6f, u * 1.2f));

        scoreT = Label("Skor", A.transform, font, u * 0.58f, Orange, TextAlignmentOptions.Right, true);
        Place(scoreT.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
              new Vector2(-14, -10), new Vector2(u * 3.8f, u * 0.8f));

        phaseT = Label("Fase", A.transform, font, u * 0.5f, Color.white, TextAlignmentOptions.Left, true);
        Place(phaseT.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0),
              new Vector2(20, 8), new Vector2(panelW - 30, u * 0.65f));

        // --- Panel B: daftar tugas (di bawah panel A) ---
        var B = Box("PanelB", root, PanelBg);
        panelB = B.rectTransform;
        Place(panelB, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
              new Vector2(16, -(16 + hA + 10)), new Vector2(panelW, u * 2f));
        var accentB = Box("Aksen", B.transform, Orange);
        accentB.rectTransform.anchorMin = new Vector2(0, 0);
        accentB.rectTransform.anchorMax = new Vector2(0, 1);
        accentB.rectTransform.pivot = new Vector2(0, 0.5f);
        accentB.rectTransform.sizeDelta = new Vector2(6, 0);
        accentB.rectTransform.anchoredPosition = Vector2.zero;

        taskT = Label("Tugas", B.transform, font, u * 0.46f, Color.white, TextAlignmentOptions.TopLeft, false);
        taskT.textWrappingMode = TextWrappingModes.Normal;
        Stretch(taskT.rectTransform, 20, 10, 12, 10);

        // --- Panel C: bar SENTER / HP / STA (kiri bawah) ---
        float rowH = u * 0.62f, gap = 6f, w = u * 6.2f;
        var C = Box("PanelC", root, PanelBg);
        Place(C.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0),
              new Vector2(16, 16), new Vector2(w + 20, 3 * rowH + 2 * gap + 20));
        BuildBar(C.transform, font, 0, rowH, gap, w, out fillSenter, out lblSenter);
        BuildBar(C.transform, font, 1, rowH, gap, w, out fillHp, out lblHp);
        BuildBar(C.transform, font, 2, rowH, gap, w, out fillSta, out lblSta);

        // --- Panel D: slot P3K dan Baterai (kanan bawah) ---
        float s = u * 2.5f;
        slotRBg = Box("SlotR", root, PanelBg);
        Place(slotRBg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
              new Vector2(-16, 16), new Vector2(s, s));
        slotR = Label("TeksR", slotRBg.transform, font, u * 0.42f, Color.white, TextAlignmentOptions.Center, true);
        Stretch(slotR.rectTransform, 2, 2, 2, 2);

        slotQBg = Box("SlotQ", root, PanelBg);
        Place(slotQBg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
              new Vector2(-16 - s - 10, 16), new Vector2(s, s));
        slotQ = Label("TeksQ", slotQBg.transform, font, u * 0.42f, Color.white, TextAlignmentOptions.Center, true);
        Stretch(slotQ.rectTransform, 2, 2, 2, 2);
    }

    void BuildBar(Transform parent, TMP_FontAsset font, int index, float rowH, float gap, float w,
                  out Image fill, out TMP_Text label)
    {
        var bg = Box("BarBg" + index, parent, new Color(0.16f, 0.17f, 0.20f, 1f));
        Place(bg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0),
              new Vector2(10, 10 + (2 - index) * (rowH + gap)), new Vector2(w, rowH));

        fill = Box("Isi", bg.transform, Color.white);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(1, 1);
        fill.rectTransform.offsetMin = new Vector2(2, 2);
        fill.rectTransform.offsetMax = new Vector2(-2, -2);

        label = Label("Label", bg.transform, font, u * 0.40f, Color.white, TextAlignmentOptions.MidlineLeft, true);
        Stretch(label.rectTransform, 10, 0, 6, 0);
    }

    // ---------------- sembunyikan HUD lama ----------------
    void HideOld()
    {
        Transform prompt = hud.transform.Find("Prompt");
        foreach (var g in hud.GetComponentsInChildren<Graphic>(true))
        {
            if (g == null) continue;
            var t = g.transform;
            if (t.IsChildOf(root)) continue;
            if (g is VignetteGraphic) continue;
            if (hud.subtitleBox != null && t.IsChildOf(hud.subtitleBox.transform)) continue;
            if (prompt != null && t.IsChildOf(prompt)) continue;
            hidden.Add(g);
            g.enabled = false;
        }
    }

    // ---------------- subtitle ----------------
    void StyleSubtitle()
    {
        if (hud.subtitleBox == null || hud.subtitleText == null) return;

        // sembunyikan latar lama (ukuran tetap)
        foreach (var img in hud.subtitleBox.GetComponentsInChildren<Image>(true))
            img.enabled = false;

        hud.subtitleText.fontSize *= 1.15f;
        hud.subtitleText.alignment = TextAlignmentOptions.Center;
        hud.subtitleText.textWrappingMode = TextWrappingModes.Normal;
        hud.subtitleText.overflowMode = TextOverflowModes.Overflow;

        // latar baru: di belakang teks, ukurannya diatur tiap frame
        var go = new GameObject("BgBaru", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(hud.subtitleText.transform.parent, false);
        go.transform.SetAsFirstSibling();
        subBg = go.GetComponent<Image>();
        subBg.color = new Color(0.03f, 0.04f, 0.07f, 0.95f);
        subBg.raycastTarget = false;
        var rt = subBg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    void FitSubtitle()
    {
        if (subBg == null || hud.subtitleBox == null || !hud.subtitleBox.activeSelf) return;

        var tr = hud.subtitleText.rectTransform;
        float w = Mathf.Max(tr.rect.width, 200f);
        Vector2 pv = hud.subtitleText.GetPreferredValues(hud.subtitleText.text, w, 0f);

        float bw = Mathf.Min(w, pv.x) + 70f;   // tambah ruang kiri-kanan
        float bh = pv.y + 36f;                 // tambah ruang atas-bawah

        subBg.rectTransform.position = tr.TransformPoint(tr.rect.center);
        subBg.rectTransform.sizeDelta = new Vector2(bw, bh);
    }

    // ---------------- tiap frame ----------------
    void Update()
    {
        if (hud == null) return;

        if (Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame)
        {
            aktif = !aktif;
            root.gameObject.SetActive(aktif);
            foreach (var g in hidden) if (g != null) g.enabled = !aktif;
            if (subBg != null) subBg.enabled = aktif;
        }
        if (!aktif) return;

        FitSubtitle();

        var clk = ShiftClock.I;

        clockT.text = hud.clockText.text;
        clockT.color = (clk != null && clk.IsFinal) ? new Color(1f, 0.3f, 0.3f) : Color.white;
        scoreT.text = hud.scoreText.text;

        string ph = hud.phaseText.text;
        phaseT.text = ph;
        phaseT.color = PhaseColor(clk != null ? clk.Phase : ph);

        // daftar tugas: warnai judul, petunjuk Tab hanya bila tugas > 2
        string judul = TaskBoard.Tasks.Count > 2 ? "TUGAS SHIFT   [Tab] perbesar" : "TUGAS SHIFT";
        string tx = hud.taskText.text.Replace("<b>TUGAS SHIFT (Tab)</b>",
                    "<color=#ffa31a><b>" + judul + "</b></color>");
        taskT.text = tx;
        float ph2 = taskT.GetPreferredValues(tx, panelW - 32f, 0f).y;
        panelB.sizeDelta = new Vector2(panelW, Mathf.Max(u * 1.2f, ph2 + 22f));

        // bar
        SetBar(fillSenter, lblSenter, PlayerVitals.FlashlightOn ? "SENTER ON" : "SENTER",
               PlayerVitals.Battery, new Color(1f, 0.72f, 0.15f));
        SetBar(fillHp, lblHp, "HP", PlayerVitals.Health, new Color(0.85f, 0.18f, 0.18f));
        SetBar(fillSta, lblSta, "STA", PlayerVitals.Stamina, new Color(0.25f, 0.72f, 0.35f));

        // slot
        SetSlot(slotQ, slotQBg, "Q", "P3K", PlayerVitals.P3K);
        SetSlot(slotR, slotRBg, "R", "Baterai", PlayerVitals.SpareBattery);
    }

    void SetBar(Image fill, TMP_Text lbl, string name, float value, Color col)
    {
        float f = Mathf.Clamp01(value / 100f);
        fill.rectTransform.anchorMax = new Vector2(f, 1f);
        lbl.text = name + "  " + Mathf.RoundToInt(value);
        if (value < 25f)
        {
            float p = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
            fill.color = Color.Lerp(col, new Color(1f, 0.15f, 0.15f), p);
        }
        else fill.color = col;
    }

    void SetSlot(TMP_Text txt, Image bg, string key, string name, int count)
    {
        string cnt = count > 0 ? "#ffffff" : "#ff6a5a";
        txt.text = "<size=150%><color=#ffd54a><b>" + key + "</b></color></size>\n" +
                   "<size=110%><b>" + name + "</b></size>\n" +
                   "<size=190%><color=" + cnt + "><b>" + count + "</b></color></size>";
        bg.color = count > 0 ? PanelBg : new Color(0.20f, 0.05f, 0.05f, 0.92f);
    }

    static Color PhaseColor(string phase)
    {
        string p = phase == null ? "" : phase.ToUpperInvariant();
        if (p.Contains("FINAL")) return new Color(1f, 0.25f, 0.25f);
        if (p.Contains("CRITICAL")) return new Color(1f, 0.35f, 0.25f);
        if (p.Contains("DANGEROUS")) return new Color(1f, 0.6f, 0.15f);
        if (p.Contains("SUSPICIOUS")) return new Color(1f, 0.88f, 0.3f);
        return new Color(0.7f, 0.95f, 0.75f);
    }

    // ---------------- helper ----------------
    static Image Box(string name, Transform parent, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size,
                          Color col, TextAlignmentOptions al, bool bold)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = col;
        t.alignment = al;
        t.raycastTarget = false;
        t.richText = true;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        if (bold) t.fontStyle = FontStyles.Bold;
        return t;
    }

    static void Place(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }
}