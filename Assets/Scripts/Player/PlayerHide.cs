using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Bersembunyi di hiding spot (objek bernama Hide1, Hide2, ...).
// GDD R12: TAHAN E di hiding spot untuk masuk. Tekan E sekali untuk keluar.
// Ditambahkan otomatis ke Player (lihat LevelBootstrap).
public class PlayerHide : MonoBehaviour
{
    public static bool IsHidden { get; private set; }
    public static Transform CurrentSpot { get; private set; }
    public static int HideCount;   // berapa kali bersembunyi (untuk statistik nanti)

    public float radius = 2.2f;                                        // jarak ke pusat hiding spot
    public Vector2 spotCenterOffset = new Vector2(0f, 1f);             // pusat spot dari pivot (collider 2x2, offset 0,1)
    public float holdSeconds = 1.0f;                                   // lama tahan E untuk bersembunyi (parameter tuning)
    public bool exitWithMoveKeys = false;                              // true = tombol gerak juga mengeluarkan

    readonly List<Transform> spots = new List<Transform>();
    readonly List<SpriteRenderer> hiddenRenderers = new List<SpriteRenderer>();
    PlayerController pc;
    TaskInteractor ti;
    float hiddenFor, holdTime;
    bool needRelease, tiSuppressed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (ShiftClock.I == null) return;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null && p.GetComponent<PlayerHide>() == null) p.AddComponent<PlayerHide>();
    }

    void Awake()
    {
        IsHidden = false;
        CurrentSpot = null;
        HideCount = 0;
    }

    void Start()
    {
        pc = GetComponent<PlayerController>();
        ti = GetComponent<TaskInteractor>();

        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name.StartsWith("Hide") && t.GetComponent<SpriteRenderer>() != null)
                spots.Add(t);
        if (spots.Count == 0)
            Debug.LogWarning("PlayerHide: tidak ada objek hiding spot (nama diawali 'Hide').");
    }

    void OnDestroy()
    {
        IsHidden = false;
        CurrentSpot = null;
    }

    void Update()
    {
        if (ShiftResult.Ended) return;
        var kb = Keyboard.current;
        if (kb == null) return;

        if (IsHidden)
        {
            hiddenFor += Time.deltaTime;
            PlayerVitals.FlashlightOn = false;
            NightHUD.Prompt("Bersembunyi  -  [E] untuk keluar", 0f);

            bool leave = kb.eKey.wasPressedThisFrame || (exitWithMoveKeys && MoveKeyPressed(kb));
            if (hiddenFor > 0.3f && leave) Exit();
            return;
        }

        bool eDown = kb.eKey.isPressed;

        // setelah keluar: E harus dilepas dulu supaya tidak langsung masuk lagi
        if (needRelease)
        {
            if (!eDown) needRelease = false;
            holdTime = 0f;
            ReleaseTasks();
            return;
        }

        // cari hiding spot terdekat
        Transform best = null;
        float bestDist = radius;
        foreach (var s in spots)
        {
            if (s == null) continue;
            float d = Vector2.Distance(transform.position, (Vector2)s.position + spotCenterOffset);
            if (d < bestDist) { bestDist = d; best = s; }
        }

        if (best == null)
        {
            holdTime = 0f;
            ReleaseTasks();
            return;
        }

        if (eDown)
        {
            holdTime += Time.deltaTime;
            if (holdTime > 0.15f && ti != null && ti.enabled) { ti.enabled = false; tiSuppressed = true; }
            NightHUD.Prompt("Bersembunyi...", Mathf.Clamp01(holdTime / holdSeconds));
            if (holdTime >= holdSeconds)
            {
                holdTime = 0f;
                Enter(best);
            }
        }
        else
        {
            holdTime = 0f;
            ReleaseTasks();
            NightHUD.Prompt("Tahan [E]  Bersembunyi", 0f);
        }
    }

    void ReleaseTasks()
    {
        if (tiSuppressed && ti != null && !IsHidden) ti.enabled = true;
        tiSuppressed = false;
    }

    void Enter(Transform spot)
    {
        IsHidden = true;
        CurrentSpot = spot;
        hiddenFor = 0f;
        HideCount++;
        tiSuppressed = false;

        hiddenRenderers.Clear();
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            if (sr.enabled) { sr.enabled = false; hiddenRenderers.Add(sr); }

        if (pc != null) pc.InputLocked = true;
        if (ti != null) ti.enabled = false;   // tugas tidak bisa dikerjakan dari dalam
        PlayerVitals.FlashlightOn = false;
        NightHUD.Say("Bersembunyi...", 2f);
    }

    public void Exit()
    {
        foreach (var sr in hiddenRenderers)
            if (sr != null) sr.enabled = true;
        hiddenRenderers.Clear();

        IsHidden = false;
        CurrentSpot = null;
        holdTime = 0f;
        needRelease = true;
        tiSuppressed = false;
        if (pc != null) pc.InputLocked = false;
        if (ti != null) ti.enabled = true;
    }

    static bool MoveKeyPressed(Keyboard kb)
    {
        return kb.wKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame ||
               kb.sKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame ||
               kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
               kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
    }
}