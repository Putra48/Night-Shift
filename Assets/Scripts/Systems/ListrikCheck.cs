using UnityEngine;
using UnityEngine.SceneManagement;

// Task tambahan Level 3 (GDD): "Cek listrik" di ruang bawah tanah. Pasang di objek kosong di basement
// (objek itu menjadi titik tujuan tugas). Muncul berkala, satu tugas sekali waktu, tidak muncul di fase Final.
// Diselesaikan lewat tahan E (sistem tugas yang sama dengan reset breaker). Tugas yang kedaluwarsa
// dihapus dan dikenai penalti oleh TaskManager.
public class ListrikCheck : MonoBehaviour
{
    [Header("Tugas")]
    public string judul = "Cek listrik (basement)";
    public float holdSeconds = 3f;
    public float batasWaktu = 100f;          // detik game; terlambat = penalti Disturbance seperti tugas lain

    [Header("Jadwal (detik game)")]
    public Vector2 jedaPertama = new Vector2(45f, 75f);
    public Vector2 jedaAntar = new Vector2(150f, 210f);

    [Header("Hanya Level 3")]
    public bool hanyaLevel3 = true;

    TaskEntry task;
    float timer;

    void Start()
    {
        if (hanyaLevel3 && !Level3())
        {
            enabled = false;
            return;
        }
        timer = Random.Range(jedaPertama.x, jedaPertama.y);
    }

    static bool Level3()
    {
        string n = SceneManager.GetActiveScene().name;
        if (n.Length > 5 && n.StartsWith("Level") && char.IsDigit(n[5])) return n[5] == '3';
        return GameSession.Level >= 3;
    }

    void Update()
    {
        var clock = ShiftClock.I;
        if (clock == null || clock.Finished || ShiftResult.Ended) return;

        float dt = Time.deltaTime * Mathf.Max(0.01f, clock.speedMultiplier);

        if (task != null)
        {
            // selesai oleh pemain, atau dihapus TaskManager karena terlambat: jadwalkan yang berikutnya
            if (!TaskBoard.Tasks.Contains(task))
            {
                task = null;
                timer = Random.Range(jedaAntar.x, jedaAntar.y);
            }
            return;
        }

        if (clock.Phase == "FINAL") return;      // GDD: fase Final tidak ada task baru

        timer -= dt;
        if (timer > 0f) return;

        task = new TaskEntry
        {
            title = judul,
            remaining = batasWaktu,
            kind = "listrik",
            external = false,
            stageNames = new[] { judul },
            stageTargets = new[] { transform },
            stageHold = new[] { holdSeconds },
            stage = 0
        };
        TaskBoard.Tasks.Insert(0, task);
        NightHUD.Say("Task baru: cek listrik di basement.", 3f);
    }

    void OnDestroy()
    {
        if (task != null) TaskBoard.Complete(task);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.7f);
#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.9f, "Cek listrik");
#endif
    }
}