using UnityEngine;

// Pasang di objek PanelBreaker. Saat ada zona lampu mati, muncul tugas "Reset breaker"
// (diselesaikan lewat TaskInteractor: tahan E). Setelah tugas selesai, semua lampu menyala.
public class BreakerPanel : MonoBehaviour
{
    public float holdSeconds = 2f;   // GDD: tahan E 2 detik

    TaskEntry task;

    void Update()
    {
        if (ShiftResult.Ended) return;

        bool anyOff = false;
        foreach (var z in LightZone.All)
            if (z.Current == LightZone.State.Off) { anyOff = true; break; }

        // tugas selesai oleh pemain -> nyalakan lampu
        if (task != null && !TaskBoard.Tasks.Contains(task))
        {
            ResetAll();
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
            title = "Reset breaker",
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

    void ResetAll()
    {
        foreach (var z in LightZone.All)
        {
            if (z.Current == LightZone.State.Off) ShiftStats.PhenomenaChecked++;
            z.TurnOn();
        }
        NightHUD.Say("Breaker di-reset. Lampu menyala kembali.", 3f);
    }
}