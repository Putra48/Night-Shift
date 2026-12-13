using System.Collections.Generic;
using UnityEngine;

// Pasang di objek PanelBreaker (Panel 1 di gudang, Panel 2 di basement).
// Tiap panel hanya mengurus zona lampu yang dikendalikannya (LightZone.breakerGroup).
// Satu tugas "Reset breaker" per panel, diselesaikan lewat TaskInteractor: tahan E.
// Level 1 dan 2: Breaker Group semua zona = 0, jadi satu panel mengurus semua zona (perilaku lama).
public class BreakerPanel : MonoBehaviour
{
    public float holdSeconds = 2f;   // GDD: tahan E 2 detik

    [Header("Nomor panel")]
    [Tooltip("0 = otomatis: ikut grup zona tempat panel berdiri (gudang = 1, basement = 2). Isi 1 atau 2 untuk memaksa.")]
    public int nomorPanel = 0;

    [Header("Zona yang gelap sejak awal (Area Luar, Basement)")]
    [Tooltip("Centang = Panel 2 memunculkan tugas 'Reset' sejak awal shift. Hilangkan centang = tugas baru muncul setelah zona itu pernah menyala lalu mati lagi.")]
    public bool tugasZonaGelapAwal = true;

    TaskEntry task;
    int panelAktif;
    bool siap;
    readonly Dictionary<LightZone, bool> pernahNyala = new Dictionary<LightZone, bool>();

    // ---------- penentuan nomor panel ----------

    void Tentukan()
    {
        panelAktif = nomorPanel;
        if (panelAktif == 0)
        {
            // cari zona berkelompok yang paling dekat dengan posisi panel
            float terbaik = float.MaxValue;
            foreach (var z in LightZone.All)
            {
                if (z.breakerGroup <= 0) continue;
                float d = JarakKeZona(z, transform.position);
                if (d < terbaik) { terbaik = d; panelAktif = z.breakerGroup; }
            }
        }
        siap = true;
    }

    static float JarakKeZona(LightZone z, Vector2 p)
    {
        Vector2 c = z.transform.position;
        float dx = Mathf.Max(0f, Mathf.Abs(p.x - c.x) - z.size.x * 0.5f);
        float dy = Mathf.Max(0f, Mathf.Abs(p.y - c.y) - z.size.y * 0.5f);
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    string NamaPanel()
    {
        if (panelAktif == 1) return "Panel 1 (gudang)";
        if (panelAktif == 2) return "Panel 2 (basement)";
        return "breaker";
    }

    // ---------- logika zona ----------

    bool Kendali(LightZone z)
    {
        return z.DikendalikanPanel(panelAktif);
    }

    // Zona gelap awal yang belum pernah menyala boleh diabaikan (kalau tugasZonaGelapAwal mati)
    bool Dihitung(LightZone z)
    {
        if (tugasZonaGelapAwal || !z.mulaiGelap) return true;
        bool pernah;
        return pernahNyala.TryGetValue(z, out pernah) && pernah;
    }

    void Update()
    {
        if (ShiftResult.Ended) return;
        if (!siap) Tentukan();

        bool anyOff = false;
        foreach (var z in LightZone.All)
        {
            if (z.Current == LightZone.State.On) pernahNyala[z] = true;
            if (!Kendali(z)) continue;
            if (z.Current == LightZone.State.Off && Dihitung(z)) anyOff = true;
        }

        // tugas selesai oleh pemain -> nyalakan zona milik panel ini
        if (task != null && !TaskBoard.Tasks.Contains(task))
        {
            ResetZona();
            task = null;
            return;
        }

        if (anyOff && task == null) task = AddTask();
        else if (!anyOff && task != null)
        {
            // lampu sudah menyala dengan cara lain (misal tes), hapus tugas
            TaskBoard.Complete(task);
            task = null;
        }
    }

    TaskEntry AddTask()
    {
        var t = new TaskEntry
        {
            title = panelAktif == 0 ? "Reset breaker" : "Reset " + NamaPanel(),
            remaining = 9999f,          // tanpa timer, tanpa penalti
            kind = "breaker",
            external = false,
            stageNames = new[] { "Reset breaker" },
            stageTargets = new[] { transform },
            stageHold = new[] { holdSeconds },
            stage = 0
        };
        TaskBoard.Tasks.Insert(0, t);   // paling atas di daftar
        return t;
    }

    void ResetZona()
    {
        int n = 0;
        foreach (var z in LightZone.All)
        {
            if (!Kendali(z) || z.Current != LightZone.State.Off) continue;

            // menyalakan zona yang memang gelap sejak awal bukan "memeriksa fenomena"
            bool pernah;
            bool awal = z.mulaiGelap && !(pernahNyala.TryGetValue(z, out pernah) && pernah);
            if (!awal) ShiftStats.PhenomenaChecked++;

            z.TurnOn();
            n++;
        }
        if (n > 0)
            NightHUD.Say(panelAktif == 0
                ? "Breaker di-reset. Lampu menyala kembali."
                : NamaPanel() + " di-reset. Lampu zona menyala kembali.", 3f);
    }

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;
        Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f);
        foreach (var z in LightZone.All)
            if (Kendali(z) && z.breakerGroup > 0)
                Gizmos.DrawLine(transform.position, z.transform.position);
    }
}