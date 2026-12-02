using System.Collections.Generic;
using UnityEngine;

// Memunculkan pelanggan secara berkala dan menyimpan titik-titik penting (pintu, kasir, titik belanja).
// Aturan GDD: Survival berhenti saat fase Dangerous, Ekonomi berhenti saat fase Final.
public class CustomerSpawner : MonoBehaviour
{
    public CustomerAI[] customerPrefabs;

    [Header("Titik (geser di Scene view)")]
    public Transform spawnPoint;      // di luar pintu masuk
    public Transform entrancePoint;   // tepat di dalam pintu masuk
    public Transform queuePoint;      // depan counter kasir (sisi pelanggan)
    public Transform shopPointsRoot;  // semua anak = titik belanja

    [Header("Pintu masuk")]
    public Door[] entranceDoors;
    public float doorOpenTime = 3.5f;

    [Header("Suara pintu masuk (nama klip di prefab AudioManager)")]
    public string suaraMasuk = "sfx_pintu_masuk";
    public string suaraKeluar = "sfx_pintu_keluar";

    [Header("Waktu muncul (mode Ekonomi)")]
    public float firstDelay = 3f;
    public Vector2 interval = new Vector2(20f, 35f);
    public int maxCustomers = 2;
    public float queueSpacing = 1f;

    readonly List<CustomerAI> alive = new List<CustomerAI>();
    float next;

    void Start()
    {
        CustomerAI.Queue.Clear();
        ShiftStats.Reset();
        next = Time.time + firstDelay;
    }

    // Aturan GDD: kapan customer baru boleh datang
    bool BolehMuncul()
    {
        var clk = ShiftClock.I;
        if (clk == null) return true;
        string fase = (clk.Phase ?? "").ToUpperInvariant();

        if (GameSession.Mode == "Survival")
            return !(fase.Contains("DANGEROUS") || fase.Contains("CRITICAL") || fase.Contains("FINAL"));

        return !fase.Contains("FINAL");   // Ekonomi: berhenti di fase Final
    }

    void Update()
    {
        alive.RemoveAll(c => c == null);
        if (!BolehMuncul()) return;   // customer yang sudah di dalam tetap dilayani sampai selesai

        if (Time.time >= next && alive.Count < maxCustomers)
        {
            Spawn();
            next = Time.time + Random.Range(interval.x, interval.y);
        }
    }

    void Spawn()
    {
        if (customerPrefabs == null || customerPrefabs.Length == 0 || spawnPoint == null) return;
        CustomerAI prefab = customerPrefabs[Random.Range(0, customerPrefabs.Length)];
        CustomerAI c = Instantiate(prefab, spawnPoint.position, Quaternion.identity);
        alive.Add(c);
        c.Begin(this);
    }

    // masuk = true: customer masuk. masuk = false: customer keluar.
    public void OpenDoors(bool masuk = true)
    {
        if (entranceDoors == null) return;
        string suara = masuk ? suaraMasuk : suaraKeluar;
        for (int i = 0; i < entranceDoors.Length; i++)
            if (entranceDoors[i] != null) entranceDoors[i].OpenFor(doorOpenTime, suara);
    }

    public List<Transform> PickShopPoints(int count)
    {
        var all = new List<Transform>();
        if (shopPointsRoot != null)
            foreach (Transform t in shopPointsRoot) all.Add(t);

        var picked = new List<Transform>();
        while (picked.Count < count && all.Count > 0)
        {
            int i = Random.Range(0, all.Count);
            picked.Add(all[i]);
            all.RemoveAt(i);
        }
        return picked;
    }

    public Vector2 QueueSlot(int index)
    {
        Vector2 p = queuePoint != null ? (Vector2)queuePoint.position : Vector2.zero;
        return p + Vector2.down * queueSpacing * Mathf.Max(0, index);
    }

    void OnDrawGizmos()
    {
        if (spawnPoint != null) { Gizmos.color = Color.blue; Gizmos.DrawWireSphere(spawnPoint.position, 0.3f); }
        if (entrancePoint != null) { Gizmos.color = Color.green; Gizmos.DrawWireSphere(entrancePoint.position, 0.3f); }
        if (queuePoint != null) { Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(queuePoint.position, 0.3f); }
        if (shopPointsRoot != null)
        {
            Gizmos.color = Color.cyan;
            foreach (Transform t in shopPointsRoot) Gizmos.DrawWireSphere(t.position, 0.3f);
        }
    }
}