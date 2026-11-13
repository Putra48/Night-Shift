using System.Collections.Generic;
using UnityEngine;

public class TaskManager : MonoBehaviour
{
    [Header("Kosongkan = dicari otomatis dari TaskSpot di scene")]
    public Transform[] stok;
    public Transform[] rak;
    public Transform[] chiller;

    [Header("Mode Ekonomi")]
    public Vector2 interval = new Vector2(20f, 35f);
    public Vector2 deadline = new Vector2(60f, 130f);
    public int maxTasks = 4;
    public float firstDelay = 5f;

    float timer;

    void Start()
    {
        if (GameSession.Mode == "Survival")
        {
            interval = new Vector2(35f, 55f);
            deadline = new Vector2(100f, 180f);
        }

        var ls = new List<Transform>();
        var lr = new List<Transform>();
        var lc = new List<Transform>();
        foreach (var s in FindObjectsByType<TaskSpot>(FindObjectsSortMode.None))
        {
            if (s.kind == TaskSpot.Kind.Stok) ls.Add(s.transform);
            else if (s.kind == TaskSpot.Kind.Rak) lr.Add(s.transform);
            else lc.Add(s.transform);
        }

        if (stok == null || stok.Length == 0)
            stok = ls.Count > 0 ? ls.ToArray() : FindByName("Stok1", "Stok2", "Stok3");
        if (chiller == null || chiller.Length == 0)
            chiller = lc.Count > 0 ? lc.ToArray() : FindByName("Chiller1", "Chiller2", "Chiller3");
        if (rak == null || rak.Length == 0)
        {
            if (lr.Count > 0) rak = lr.ToArray();
            else
            {
                var root = GameObject.Find("TitikBelanja");
                var list = new List<Transform>();
                if (root != null)
                    foreach (Transform c in root.transform)
                        if (!c.name.ToLower().Contains("chiller")) list.Add(c);
                rak = list.ToArray();
            }
        }
        timer = firstDelay;
    }

    static Transform[] FindByName(params string[] names)
    {
        var list = new List<Transform>();
        foreach (var n in names)
        {
            var g = GameObject.Find(n);
            if (g != null) list.Add(g.transform);
        }
        return list.ToArray();
    }

    bool Has(string kind)
    {
        foreach (var t in TaskBoard.Tasks) if (t.kind == kind) return true;
        return false;
    }

    void Update()
    {
        var clk = ShiftClock.I;
        if (clk != null && clk.Finished) return;

        // task terlambat
        for (int i = TaskBoard.Tasks.Count - 1; i >= 0; i--)
        {
            var t = TaskBoard.Tasks[i];
            if (!t.external && t.remaining <= 0f)
            {
                TaskBoard.Tasks.RemoveAt(i);
                TaskBoard.Penalty();
            }
        }

        // fase Final: tidak ada task baru
        if (clk != null && clk.IsFinal) return;

        timer -= Time.deltaTime * (clk != null ? clk.speedMultiplier : 1f);
        if (timer > 0f) return;
        timer = Random.Range(interval.x, interval.y);

        int active = 0;
        foreach (var t in TaskBoard.Tasks) if (!t.external) active++;
        if (active >= maxTasks) return;

        bool hasR = Has("refill"), hasC = Has("chiller");
        if (hasR && hasC) return;
        bool refill = hasR ? false : (hasC ? true : Random.value < 0.5f);

        if (refill) SpawnRefill(); else SpawnChiller();
    }

    void SpawnRefill()
    {
        if (stok.Length == 0 || rak.Length == 0) return;
        Transform s = stok[Random.Range(0, stok.Length)];
        Transform r = rak[Random.Range(0, rak.Length)];

        var spot = r.GetComponent<TaskSpot>();
        string rName = (spot != null && spot.label != "") ? spot.label : r.name.Replace("Titik_", "");

        var t = TaskBoard.Add("Ambil stok di gudang", Random.Range(deadline.x, deadline.y));
        t.kind = "refill";
        t.stageNames = new[] { "Ambil stok di gudang", "Isi " + rName };
        t.stageTargets = new[] { s, r };
        t.stageHold = new[] { 3f, 3f };
    }

    void SpawnChiller()
    {
        if (chiller.Length == 0) return;
        Transform c = chiller[Random.Range(0, chiller.Length)];

        var t = TaskBoard.Add("Cek suhu chiller", Random.Range(deadline.x, deadline.y));
        t.kind = "chiller";
        t.stageNames = new[] { "Cek suhu chiller" };
        t.stageTargets = new[] { c };
        t.stageHold = new[] { 2f };
    }
}