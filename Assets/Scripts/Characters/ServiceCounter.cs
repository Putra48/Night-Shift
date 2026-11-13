using UnityEngine;
using UnityEngine.InputSystem;

public class ServiceCounter : MonoBehaviour
{
    public Transform servicePoint;
    public float radius = 1.5f;
    public float holdTime = 2f;
    public int scorePerCustomer = 10;

    Transform player;
    PlayerController pc;
    float progress;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            pc = p.GetComponent<PlayerController>();
        }
    }

    void Update()
    {
        CustomerAI front = CustomerAI.Queue.Count > 0 ? CustomerAI.Queue[0] : null;
        bool ready = front != null && front.IsFront && player != null && servicePoint != null &&
                     Vector2.Distance(player.position, servicePoint.position) <= radius;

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

    void OnDrawGizmos()
    {
        if (servicePoint == null) return;
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(servicePoint.position, radius);
    }
}