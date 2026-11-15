using UnityEngine;
using UnityEngine.InputSystem;

public class TaskInteractor : MonoBehaviour
{
    public float radius = 1.8f;

    PlayerController pc;
    TaskEntry current;
    float progress;

    void Awake() { pc = GetComponent<PlayerController>(); }

    void Update()
    {
        current = null;
        float best = radius;
        foreach (var t in TaskBoard.Tasks)
        {
            if (t.stageTargets == null || t.stage >= t.stageTargets.Length) continue;
            Transform tg = t.stageTargets[t.stage];
            if (tg == null) continue;
            float d = Vector2.Distance(transform.position, tg.position);
            if (d < best) { best = d; current = t; }
        }

        var kb = Keyboard.current;
        if (current != null && kb != null && kb.eKey.isPressed)
        {
            progress += Time.deltaTime;
            if (pc != null) pc.InputLocked = true;
            if (progress >= current.stageHold[current.stage])
            {
                progress = 0f;
                Advance(current);
                current = null;
                if (pc != null) pc.InputLocked = false;
            }
        }
        else if (progress > 0f)
        {
            progress = 0f;
            if (pc != null) pc.InputLocked = false;
        }

        if (current != null && current.stage < current.stageNames.Length)
            NightHUD.Prompt("Tahan [E]  " + current.stageNames[current.stage],
                            progress / current.stageHold[current.stage]);
    }

    void Advance(TaskEntry t)
    {
        t.stage++;
        if (t.stage >= t.stageTargets.Length)
        {
            TaskBoard.Complete(t);
            // tugas fenomena (breaker, pintu) tidak memberi skor dan tidak dihitung sebagai task kerja
            if (t.kind != "breaker" && t.kind != "door" && t.kind != "item")
            {
                TaskBoard.Reward(10);
                ShiftStats.Served++;
            }
        }
        else
        {
            t.title = t.stageNames[t.stage];
            NightHUD.Say("Stok diambil. " + t.title, 2.5f);
        }
    }
}