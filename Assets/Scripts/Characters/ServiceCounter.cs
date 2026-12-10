using UnityEngine;
using UnityEngine.InputSystem;

public class ServiceCounter : MonoBehaviour
{
    public Transform servicePoint;
    public float radius = 1.5f;
    public float holdTime = 2f;
    public int scorePerCustomer = 10;

    [Header("Diagnosis")]
    public bool tampilkanLog = true;   // matikan setelah masalah selesai

    Transform player;
    PlayerController pc;
    CustomerSpawner spawner;
    float progress;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            pc = p.GetComponent<PlayerController>();
        }
        spawner = FindFirstObjectByType<CustomerSpawner>();
    }

    void Update()
    {
        CustomerAI front = CustomerAI.Queue.Count > 0 ? CustomerAI.Queue[0] : null;
        bool dekat = player != null && servicePoint != null &&
                     Vector2.Distance(player.position, servicePoint.position) <= radius;
        bool ready = front != null && front.IsFront && dekat;

        if (tampilkanLog && Time.frameCount % 60 == 0) Laporkan(front, dekat);

        var kb = Keyboard.current;
        if (ready && kb != null && kb.eKey.isPressed)
        {
            progress += Time.deltaTime;
            if (pc != null) pc.InputLocked = true;
            if (progress >= holdTime)
            {
                front.Serve();
                TaskBoard.Reward(scorePerCustomer);
                ShiftStats.Served++;
                progress = 0f;
                ready = false;
                if (pc != null) pc.InputLocked = false;
            }
        }
        else if (progress > 0f)
        {
            progress = 0f;
            if (pc != null) pc.InputLocked = false;
        }

        if (ready)
            NightHUD.Prompt("Tahan [E]  Layani pelanggan", progress / holdTime);
    }

    void Laporkan(CustomerAI front, bool dekat)
    {
        string sebab;
        if (player == null) sebab = "PEMAIN TIDAK DITEMUKAN (cek Tag 'Player' pada objek Player)";
        else if (servicePoint == null) sebab = "servicePoint KOSONG (isi di Inspector ServiceCounter)";
        else if (front == null) sebab = "belum ada customer di antrean";
        else if (!front.IsFront) sebab = "customer belum dianggap di depan antrean (IsFront=False)";
        else if (!dekat) sebab = "PEMAIN TERLALU JAUH dari servicePoint";
        else sebab = "SIAP: tahan E untuk melayani";

        string jarakPemain = (player != null && servicePoint != null)
            ? Vector2.Distance(player.position, servicePoint.position).ToString("F2") : "n/a";

        string jarakSlot = "n/a";
        if (front != null && spawner != null)
            jarakSlot = Vector2.Distance(front.transform.position, spawner.QueueSlot(0)).ToString("F2");

        Debug.Log("[Layani] " + sebab +
                  " | antrean=" + CustomerAI.Queue.Count +
                  " | jarakPemainKeServicePoint=" + jarakPemain + " (maks " + radius + ")" +
                  " | jarakCustomerKeSlot0=" + jarakSlot + " (maks 0.4)");
    }

    void OnDrawGizmos()
    {
        if (servicePoint != null)
        {
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(servicePoint.position, radius);
        }
        if (spawner == null) spawner = FindFirstObjectByType<CustomerSpawner>();
        if (spawner != null && spawner.queuePoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(spawner.QueueSlot(0), 0.4f);
        }
    }
}