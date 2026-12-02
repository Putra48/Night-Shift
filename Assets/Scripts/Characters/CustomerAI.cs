using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterAnimator))]
public class CustomerAI : MonoBehaviour
{
    public static readonly List<CustomerAI> Queue = new List<CustomerAI>();

    public float speed = 1.8f;
    public Vector2Int shopCount = new Vector2Int(1, 3);
    public Vector2 browseTime = new Vector2(2f, 4f);
    public float patience = 40f;

    CustomerSpawner spawner;
    CharacterAnimator anim;
    bool atSlot;
    TaskEntry task;

    public bool Served { get; private set; }
    public bool IsFront { get { return atSlot && Queue.Count > 0 && Queue[0] == this; } }

    void Awake()
    {
        anim = GetComponent<CharacterAnimator>();
    }

    public void Begin(CustomerSpawner s)
    {
        spawner = s;
        StartCoroutine(Run());
    }

    public void Serve()
    {
        Served = true;
    }

    void OnDestroy()
    {
        Queue.Remove(this);
        if (task != null) TaskBoard.Complete(task);
    }

    IEnumerator Run()
    {
        // 1. masuk (suara pintu masuk)
        spawner.OpenDoors(true);
        yield return MoveTo(spawner.entrancePoint.position);

        // 2. pilih barang
        int count = Random.Range(shopCount.x, shopCount.y + 1);
        List<Transform> stops = spawner.PickShopPoints(count);
        for (int i = 0; i < stops.Count; i++)
        {
            yield return Walk(stops[i].position);
            anim.Velocity = Vector2.zero;
            anim.Face(Vector2.up);
            anim.Reach = true;
            yield return new WaitForSeconds(Random.Range(browseTime.x, browseTime.y));
            anim.Reach = false;
        }

        // 3. antre di kasir
        Queue.Add(this);
        task = TaskBoard.Add("Layani customer", patience, true);
        task.kind = "customer";

        float waited = 0f;
        while (!Served && waited < patience)
        {
            Vector2 slot = spawner.QueueSlot(Queue.IndexOf(this));
            if (Vector2.Distance(transform.position, slot) > 0.4f)
            {
                atSlot = false;
                yield return Walk(slot);
            }
            else
            {
                anim.Velocity = Vector2.zero;
                anim.Face(Vector2.up);
                atSlot = true;
                waited += Time.deltaTime;
                yield return null;
            }
        }
        atSlot = false;
        Queue.Remove(this);
        if (task != null) { TaskBoard.Complete(task); task = null; }

        if (!Served)
        {
            ShiftStats.Rating = Mathf.Max(0f, ShiftStats.Rating - 0.5f);
            TaskBoard.Penalty();   // Penalty() sudah menambah ShiftStats.Missed
        }

        // 4. keluar: pintu dibuka saat customer sudah dekat, bukan di awal perjalanan
        StartCoroutine(BukaPintuSaatDekat(1.5f));
        yield return Walk(spawner.entrancePoint.position);
        yield return MoveTo(spawner.spawnPoint.position);
        Destroy(gameObject);
    }

    // Tunggu sampai customer dekat pintu masuk, lalu buka pintunya (suara pintu keluar).
    IEnumerator BukaPintuSaatDekat(float jarak)
    {
        Vector2 pintu = spawner.entrancePoint.position;
        while (Vector2.Distance(transform.position, pintu) > jarak)
            yield return null;
        spawner.OpenDoors(false);
    }

    IEnumerator Walk(Vector2 target)
    {
        List<Vector2> path;
        if (TileNav.Instance != null) path = TileNav.Instance.FindPath(transform.position, target);
        else { path = new List<Vector2>(); path.Add(target); }

        for (int i = 0; i < path.Count; i++)
            yield return MoveTo(path[i]);
    }

    IEnumerator MoveTo(Vector2 target)
    {
        while (Vector2.Distance(transform.position, target) > 0.05f)
        {
            Vector2 pos = transform.position;
            Vector2 dir = (target - pos).normalized;
            transform.position = Vector2.MoveTowards(pos, target, speed * Time.deltaTime);
            anim.Velocity = dir * speed;
            yield return null;
        }
        anim.Velocity = Vector2.zero;
    }
}