using System.Collections.Generic;
using UnityEngine;

// Fenomena F02: barang di rak berpindah. Muncul barang salah tempat di lantai depan rak,
// pemain harus mengembalikannya (tahan E). Mulai fase Suspicious, sesuai GDD Level 1.
// Bisa palsu (R06: +5 skor) atau nyata (R07: kehadiran entity +25).
public class ItemPhenomenon : MonoBehaviour
{
    public Sprite itemSprite;          // kosong = pakai Resources/BarangBerpindah, lalu gambar kotak bawaan
    public float holdSeconds = 2f;

    [Header("Tes cepat (saat Play)")]
    public bool triggerRealNow;
    public bool triggerFakeNow;

    class Moved { public GameObject go; public TaskEntry task; public bool real; }

    readonly List<Transform> racks = new List<Transform>();
    readonly List<Moved> active = new List<Moved>();
    float timer;
    static Sprite fallback;

    // Menempel otomatis ke objek Fenomena (yang punya LightPhenomenon)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        var lp = FindFirstObjectByType<LightPhenomenon>();
        if (lp != null && lp.GetComponent<ItemPhenomenon>() == null)
            lp.gameObject.AddComponent<ItemPhenomenon>();
    }

    void Start()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Rak") && t.GetComponent<SpriteRenderer>() != null)
                racks.Add(t);
        if (racks.Count == 0)
            Debug.LogWarning("ItemPhenomenon: tidak ada objek rak (nama diawali 'Rak'). F02 tidak akan muncul.");

        if (itemSprite == null) itemSprite = Resources.Load<Sprite>("BarangBerpindah");
        if (itemSprite == null) itemSprite = MakeFallback();

        timer = Random.Range(60f, 90f);
    }

    void Update()
    {
        var clock = ShiftClock.I;
        if (clock == null || clock.Finished || ShiftResult.Ended || racks.Count == 0) return;

        // tugas selesai oleh pemain -> hapus barang, hitung fenomena diperiksa
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (!TaskBoard.Tasks.Contains(active[i].task))
            {
                var m = active[i];
                if (m.go != null) Destroy(m.go);
                ShiftStats.PhenomenaChecked++;
                if (m.real)
                {
                    EntityAI.AddPresence(25f);                       // R07
                    NightHUD.Say("Ada yang tidak beres...", 3f);
                }
                else
                {
                    ShiftStats.Score += 5;                           // R06
                    NightHUD.Say("Ternyata bukan apa-apa.  +5", 3f);
                }
                active.RemoveAt(i);
            }
        }

        if (triggerRealNow) { triggerRealNow = false; Trigger(true); }
        if (triggerFakeNow) { triggerFakeNow = false; Trigger(false); }

        if (clock.Phase == "NORMAL") return;   // GDD: fase Normal hanya fenomena ringan

        timer -= Time.deltaTime * clock.speedMultiplier;
        if (timer > 0f) return;

        switch (clock.Phase)
        {
            case "SUSPICIOUS": timer = Random.Range(60f, 90f); break;
            case "DANGEROUS":  timer = Random.Range(40f, 60f); break;
            default:           timer = Random.Range(30f, 45f); break;
        }
        if (active.Count >= 1) return;   // satu barang pada satu waktu
        Trigger(Random.value < LightPhenomenon.RealChance(clock.Phase));
    }

    void Trigger(bool real)
    {
        if (racks.Count == 0 || active.Count >= 2) return;

        var rack = racks[Random.Range(0, racks.Count)];
        var rsr = rack.GetComponent<SpriteRenderer>();
        Bounds b = rsr.bounds;
        float margin = Mathf.Min(0.8f, b.extents.x * 0.5f);
        float x = Random.Range(b.min.x + margin, b.max.x - margin);
        float y = b.min.y - 0.7f;                       // lantai tepat di depan rak
        var pos = new Vector3(x, y, 0f);

        var go = new GameObject("BarangBerpindah");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = itemSprite;
        sr.sortingOrder = Mathf.RoundToInt(-pos.y * 10f);

        var t = new TaskEntry
        {
            title = "Kembalikan barang",
            remaining = 9999f,                // tanpa timer, tanpa penalti
            kind = "item",
            external = false,
            stageNames = new[] { "Kembalikan barang ke rak" },
            stageTargets = new[] { go.transform },
            stageHold = new[] { holdSeconds },
            stage = 0
        };
        TaskBoard.Tasks.Insert(0, t);
        active.Add(new Moved { go = go, task = t, real = real });

        ShiftStats.PhenomenaTotal++;
        NightHUD.Say("Ada barang yang bergeser dari rak...", 4f);
    }

    // Gambar kotak kecil bawaan (placeholder) kalau belum ada sprite sendiri
    static Sprite MakeFallback()
    {
        if (fallback != null) return fallback;
        int w = 16, h = 14;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        var border = new Color(0.35f, 0.22f, 0.10f);
        var fill = new Color(0.76f, 0.55f, 0.30f);
        var tape = new Color(0.92f, 0.82f, 0.58f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = fill;
                if (x == 0 || y == 0 || x == w - 1 || y == h - 1) c = border;
                else if (x == w / 2 || x == w / 2 - 1) c = tape;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        fallback = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return fallback;
    }
}