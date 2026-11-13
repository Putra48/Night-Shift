using UnityEngine;
using UnityEngine.InputSystem;

public class VitalsSystem : MonoBehaviour
{
    [Header("Stamina (laporan: sprint -20/dtk)")]
    public float staminaDrain = 20f;
    public float staminaRegen = 15f;
    public float regenDelay = 1f;
    public float unlockAt = 20f;

    [Header("Senter (laporan: -1%/dtk)")]
    public float batteryDrain = 1f;

    [Header("Item (laporan)")]
    public float p3kTime = 1.5f;
    public float p3kHeal = 40f;
    public float spareBatteryBonus = 50f;

    PlayerController pc;
    float regenTimer;
    float healProgress;
    bool healing;

    void Awake() { pc = GetComponent<PlayerController>(); }

    void Update()
    {
        float dt = Time.deltaTime;
        var kb = Keyboard.current;

        // ---- Stamina ----
        if (pc != null && pc.Sprinting)
        {
            PlayerVitals.Stamina -= staminaDrain * dt;
            regenTimer = regenDelay;
            if (PlayerVitals.Stamina <= 0f)
            {
                PlayerVitals.Stamina = 0f;
                if (!PlayerVitals.SprintLocked)
                {
                    PlayerVitals.SprintLocked = true;
                    NightHUD.Say("Stamina habis", 1.5f);
                }
            }
        }
        else
        {
            regenTimer -= dt;
            if (regenTimer <= 0f)
                PlayerVitals.Stamina = Mathf.Min(100f, PlayerVitals.Stamina + staminaRegen * dt);
        }
        if (PlayerVitals.SprintLocked && PlayerVitals.Stamina >= unlockAt)
            PlayerVitals.SprintLocked = false;

        // ---- Senter ----
        if (kb != null && kb.fKey.wasPressedThisFrame)
        {
            if (PlayerVitals.Battery > 0f) PlayerVitals.FlashlightOn = !PlayerVitals.FlashlightOn;
            else NightHUD.Say("Baterai senter habis", 2f);
        }
        if (PlayerVitals.FlashlightOn)
        {
            PlayerVitals.Battery -= batteryDrain * dt;
            if (PlayerVitals.Battery <= 0f)
            {
                PlayerVitals.Battery = 0f;
                PlayerVitals.FlashlightOn = false;
                NightHUD.Say("Baterai senter habis", 2.5f);
            }
        }

        // ---- Baterai cadangan (R) ----
        if (kb != null && kb.rKey.wasPressedThisFrame &&
            PlayerVitals.SpareBattery > 0 && PlayerVitals.Battery < 100f)
        {
            PlayerVitals.SpareBattery--;
            PlayerVitals.Battery = Mathf.Min(100f, PlayerVitals.Battery + spareBatteryBonus);
            NightHUD.Say("Baterai +50%", 2f);
        }

        // ---- P3K (Q) ----
        if (!healing && kb != null && kb.qKey.wasPressedThisFrame &&
            PlayerVitals.P3K > 0 && PlayerVitals.Health > 0f && PlayerVitals.Health < 100f)
        {
            healing = true;
            healProgress = 0f;
        }
        if (healing)
        {
            healProgress += dt;
            if (pc != null) pc.InputLocked = true;
            NightHUD.Prompt("Memakai P3K...", healProgress / p3kTime);
            if (healProgress >= p3kTime)
            {
                healing = false;
                PlayerVitals.P3K--;
                PlayerVitals.Health = Mathf.Min(100f, PlayerVitals.Health + p3kHeal);
                if (pc != null) pc.InputLocked = false;
                NightHUD.Say("HP +" + Mathf.RoundToInt(p3kHeal), 2f);
            }
        }
    }

    [ContextMenu("Tes: beri item dan kurangi HP")]
    void TesItem()
    {
        PlayerVitals.P3K = 2;
        PlayerVitals.SpareBattery = 2;
        PlayerVitals.Health = 40f;
        PlayerVitals.Battery = 40f;
    }
}