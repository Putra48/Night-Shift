using System.Collections.Generic;
using UnityEngine;

public class TaskEntry
{
    public string title;
    public float remaining;
    public string kind;            // "customer", "refill", "chiller"
    public bool external;          // true = dikelola script lain (customer)
    public string[] stageNames;
    public Transform[] stageTargets;
    public float[] stageHold;
    public int stage;
}

public static class TaskBoard
{
    public static readonly List<TaskEntry> Tasks = new List<TaskEntry>();

    public static TaskEntry Add(string title, float seconds, bool external = false)
    {
        var t = new TaskEntry { title = title, remaining = seconds, external = external };
        Tasks.Add(t);
        return t;
    }
    public static void Complete(TaskEntry t) { Tasks.Remove(t); }
    public static void Clear() { Tasks.Clear(); }
    public static void Tick(float dt) { foreach (var t in Tasks) t.remaining -= dt; }

    public static void Reward(int score)
    {
        ShiftStats.Score += score;
        PlayerVitals.Disturbance = Mathf.Max(0f, PlayerVitals.Disturbance - 5f);

        string msg = "Task selesai  +" + score;
        bool surv = GameSession.Mode == "Survival";
        float chanceP3K = surv ? 0.15f : 0.30f;
        float chanceBat = surv ? 0.20f : 0.40f;

        if (Random.value < chanceP3K && !(surv && PlayerVitals.P3KFound >= 2))
        {
            PlayerVitals.P3K++;
            PlayerVitals.P3KFound++;
            msg += "   |   Dapat P3K  [Q]";
        }
        else if (Random.value < chanceBat)
        {
            PlayerVitals.SpareBattery++;
            msg += "   |   Dapat baterai cadangan  [R]";
        }
        NightHUD.Say(msg, 3f);
    }

    public static void Penalty()
    {
        ShiftStats.Missed++;   // dihitung di layar hasil shift
        float add = GameSession.Mode == "Survival" ? 12f : 7f;
        PlayerVitals.Disturbance = Mathf.Min(100f, PlayerVitals.Disturbance + add);
        NightHUD.Say("Task terlambat", 2.5f);
    }
}

public static class PlayerVitals
{
    public static float Health = 100f, Stamina = 100f, Battery = 100f;
    public static float Disturbance;     // 0-100, tersembunyi
    public static int P3K, SpareBattery, P3KFound;
    public static bool FlashlightOn, SprintLocked;

    public static void Reset()
    {
        Health = 100f; Stamina = 100f; Battery = 100f;
        Disturbance = 0f;
        P3K = 0; SpareBattery = 0; P3KFound = 0;
        FlashlightOn = false; SprintLocked = false;
    }
}