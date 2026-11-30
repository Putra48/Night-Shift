using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Task "Bersihkan tumpahan" (GDD Level 2+) + fenomena F06 "Tumpahan aneh".
// Palsu = tumpahan biasa (R06: skor). Nyata = tumpahan gelap (R07: kehadiran entity +25).
// Menempel otomatis ke objek TaskManager. Hanya aktif di Level 2 ke atas.
// Titik muncul = anak objek "TitikTumpahan" (cadangan: anak "TitikBelanja").
// Komponen ini dibuat saat Play, jadi nilai diubah di kode ini, bukan di Inspector.
public class SpillTask : MonoBehaviour
{
    public float holdSeconds = 2f;     // GDD: 2 detik
    public int maxSpill = 2;           // maksimal tumpahan aktif bersamaan
    public int rewardScore = 5;        // hadiah tumpahan biasa (R06)

    [Header("Tes cepat (saat Play)")]
    public bool triggerRealNow;        // tumpahan gelap (nyata)
    public bool triggerFakeNow;        // tumpahan biasa (palsu)

    class Spill { public GameObject go; public TaskEntry task; public bool real; }

    readonly List<Transform> points = new List<Transform>();
    readonly List<Spill> active = new List<Spill>();
    TaskManager tm;
    Sprite puddleSprite, signSprite;
    float timer;
    static Sprite puddleFallback;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Attach();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) { Attach(); }

    static void Attach()
    {
        var t = FindFirstObjectByType<TaskManager>();
        if (t != null && t.GetComponent<SpillTask>() == null)
            t.gameObject.AddComponent<SpillTask>();
    }

    void Start()
    {
        if (GameSession.Level < 2) { Destroy(this); return; }   // GDD: tumpahan mulai Level 2

        tm = GetComponent<TaskManager>();

        var root = GameObject.Find("TitikTumpahan");
        if (root == null) root = GameObject.Find("TitikBelanja");
        if (root != null)
            foreach (Transform c in root.transform) points.Add(c);
        if (points.Count == 0)
            Debug.LogWarning("SpillTask: tidak ada titik. Buat objek 'TitikTumpahan' berisi titik-titik anak.");

        puddleSprite = Resources.Load<Sprite>("Tumpahan");      // Assets/Resources/Tumpahan.png
        if (puddleSprite == null) puddleSprite = MakePuddle();
        signSprite = Resources.Load<Sprite>("PapanLicin");      // Assets/Resources/PapanLicin.png (opsional)

        timer = Random.Range(40f, 60f);
    }

    void Update()
    {
        var clk = ShiftClock.I;
        if (clk == null || clk.Finished || ShiftResult.Ended) return;

        // task yang sudah hilang dari daftar: dibersihkan pemain, atau kedaluwarsa
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var s = active[i];
            if (TaskBoard.Tasks.Contains(s.task)) continue;

            bool expired = s.task.remaining <= 0.01f;    // sudah dihapus TaskManager + Penalty()
            if (s.go != null) Destroy(s.go);

            if (s.real) ShiftStats.PhenomenaChecked++;
            if (!expired)
            {
                if (s.real)
                {
                    EntityAI.AddPresence(25f);                       // R07
                    NightHUD.Say("Ada yang tidak beres...", 3f);
                }
                else
                {
                    TaskBoard.Reward(rewardScore);                   // R04/R06
                }
            }
            active.RemoveAt(i);
        }

        if (triggerRealNow) { triggerRealNow = false; Spawn(true, false); }
        if (triggerFakeNow) { triggerFakeNow = false; Spawn(false, false); }

        if (clk.IsFinal) return;                         // fase Final: tidak ada task baru

        timer -= Time.deltaTime * clk.speedMultiplier;
        if (timer > 0f) return;

        switch (clk.Phase)
        {
            case "NORMAL":     timer = Random.Range(70f, 100f); break;
            case "SUSPICIOUS": timer = Random.Range(55f, 85f);  break;
            case "DANGEROUS":  timer = Random.Range(45f, 65f);  break;
            default:           timer = Random.Range(35f, 55f);  break;
        }

        // fase Normal: hanya tumpahan biasa. Mulai Suspicious: peluang nyata mengikuti fase.
        bool real = clk.Phase != "NORMAL" && Random.value < LightPhenomenon.RealChance(clk.Phase);
        Spawn(real, true);
    }

    void Spawn(bool real, bool respectLimit)
    {
        if (points.Count == 0 || active.Count >= maxSpill) return;

        if (respectLimit && tm != null)
        {
            int n = 0;
            foreach (var t in TaskBoard.Tasks) if (!t.external) n++;
            if (n >= tm.maxTasks) return;
        }

        // pilih titik yang tidak dekat tumpahan lain
        Transform p = null;
        for (int tries = 0; tries < 12 && p == null; tries++)
        {
            var c = points[Random.Range(0, points.Count)];
            bool used = false;
            foreach (var s in active)
                if (s.go != null && Vector2.Distance(s.go.transform.position, c.position) < 2f) used = true;
            if (!used) p = c;
        }
        if (p == null) return;

        Vector3 pos = p.position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.2f, 0.2f), 0f);

        var go = new GameObject(real ? "TumpahanGelap" : "Tumpahan");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = puddleSprite;
        sr.sortingOrder = -900;                          // di atas lantai (-1000), di bawah objek lain
        sr.color = real ? new Color(0.30f, 0.15f, 0.35f, 1f) : Color.white;

        // tanda "!" di HUD tepat di tengah genangan
        var tanda = new GameObject("Tanda");
        tanda.transform.SetParent(go.transform, false);
        tanda.transform.position = pos;

        if (signSprite != null && !real)                 // papan lantai basah hanya untuk tumpahan biasa
        {
            var sg = new GameObject("PapanLicin");
            sg.transform.SetParent(go.transform, false);
            sg.transform.position = pos + new Vector3(0.9f, 0.25f, 0f);
            var ssr = sg.AddComponent<SpriteRenderer>();
            ssr.sprite = signSprite;
            ssr.sortingOrder = Mathf.RoundToInt(-sg.transform.position.y * 10f);
        }

        float dl = tm != null ? Random.Range(tm.deadline.x, tm.deadline.y) : 120f;
        var t2 = TaskBoard.Add("Bersihkan tumpahan", dl);
        t2.kind = "item";                                // jenis yang sama dengan barang berpindah
        t2.stageNames = new[] { "Bersihkan tumpahan" };
        t2.stageTargets = new[] { go.transform };
        t2.stageHold = new[] { holdSeconds };

        active.Add(new Spill { go = go, task = t2, real = real });

        if (real) ShiftStats.PhenomenaTotal++;
        NightHUD.Say(real ? "Ada tumpahan aneh di lantai..." : "Ada tumpahan di lantai.", 4f);
    }

    // genangan bawaan (placeholder) bila Resources/Tumpahan belum ada
    static Sprite MakePuddle()
    {
        if (puddleFallback != null) return puddleFallback;
        int w = 40, h = 20;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        var fill = new Color(0.31f, 0.62f, 0.84f, 0.85f);
        var edge = new Color(0.18f, 0.44f, 0.63f, 0.90f);
        var shine = new Color(0.56f, 0.82f, 0.94f, 0.85f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = (x - (w - 1) / 2f) / (w / 2f);
                float ny = (y - (h - 1) / 2f) / (h / 2f);
                float d = nx * nx + ny * ny;
                Color c = Color.clear;
                if (d <= 1f) c = d > 0.78f ? edge : fill;
                if (d < 0.3f && nx < 0f && ny > 0f) c = shine;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        puddleFallback = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return puddleFallback;
    }
}