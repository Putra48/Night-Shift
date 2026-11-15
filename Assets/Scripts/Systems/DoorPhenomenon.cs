using System.Collections.Generic;
using UnityEngine;

// Fenomena F03: pintu ruangan (pintu gudang) terbuka sendiri. Pemain harus memeriksa dan
// menutupnya (tahan E). Muncul mulai fase Suspicious, sesuai GDD Level 1.
public class DoorPhenomenon : MonoBehaviour
{
    public float holdSeconds = 1.5f;

    [Header("Tes cepat (saat Play)")]
    public bool triggerNow;

    class Haunting { public Door door; public TaskEntry task; }

    readonly List<Door> doors = new List<Door>();
    readonly List<Haunting> active = new List<Haunting>();
    float timer;

    void Start()
    {
        foreach (var d in FindObjectsByType<Door>(FindObjectsSortMode.None))
            if (d.openNearPlayer) doors.Add(d);
        if (doors.Count == 0)
            Debug.LogWarning("DoorPhenomenon: tidak ada pintu dengan Open Near Player aktif. F03 tidak akan muncul.");
        timer = Random.Range(50f, 80f);
    }

    void Update()
    {
        var clock = ShiftClock.I;
        if (clock == null || clock.Finished || ShiftResult.Ended || doors.Count == 0) return;

        // pintu sudah diperiksa pemain (tugas selesai) -> tutup
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (!TaskBoard.Tasks.Contains(active[i].task))
            {
                active[i].door.Settle();
                ShiftStats.PhenomenaChecked++;
                NightHUD.Say("Pintu ditutup. Tidak ada siapa-siapa.", 3f);
                active.RemoveAt(i);
            }
        }

        if (triggerNow) { triggerNow = false; Trigger(); }

        if (clock.Phase == "NORMAL") return;   // GDD: fase Normal hanya fenomena ringan (lampu)

        timer -= Time.deltaTime * clock.speedMultiplier;
        if (timer > 0f) return;

        switch (clock.Phase)
        {
            case "SUSPICIOUS": timer = Random.Range(50f, 80f); break;
            case "DANGEROUS":  timer = Random.Range(35f, 55f); break;
            default:           timer = Random.Range(25f, 40f); break;
        }
        if (active.Count >= 1) return;   // satu pintu pada satu waktu
        Trigger();
    }

    void Trigger()
    {
        var closed = new List<Door>();
        foreach (var d in doors)
        {
            bool busy = false;
            foreach (var h in active) if (h.door == d) busy = true;
            if (!busy) closed.Add(d);
        }
        if (closed.Count == 0) return;

        var pick = closed[Random.Range(0, closed.Count)];
        pick.Haunt();
        ShiftStats.PhenomenaTotal++;

        var t = new TaskEntry
        {
            title = "Periksa pintu",
            remaining = 9999f,           // tanpa timer, tanpa penalti
            kind = "door",
            external = false,
            stageNames = new[] { "Periksa dan tutup pintu" },
            stageTargets = new[] { pick.transform },
            stageHold = new[] { holdSeconds },
            stage = 0
        };
        TaskBoard.Tasks.Insert(0, t);
        active.Add(new Haunting { door = pick, task = t });
        NightHUD.Say("Sebuah pintu terbuka sendiri...", 4f);
    }
}