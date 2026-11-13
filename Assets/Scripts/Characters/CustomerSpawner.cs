using System.Collections.Generic;
using UnityEngine;

// Memunculkan pelanggan secara berkala dan menyimpan titik-titik penting (pintu, kasir, titik belanja).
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

    void Update()
    {
        alive.RemoveAll(c => c == null);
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

    public void OpenDoors()
    {
        if (entranceDoors == null) return;
        for (int i = 0; i < entranceDoors.Length; i++)
            if (entranceDoors[i] != null) entranceDoors[i].OpenFor(doorOpenTime);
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
