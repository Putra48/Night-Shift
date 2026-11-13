using UnityEngine;

public class ShiftClock : MonoBehaviour
{
    public static ShiftClock I;

    [Header("Durasi shift (detik nyata). Laporan: ±16 menit")]
    public float shiftRealSeconds = 960f;
    [Header("Untuk tes cepat, isi 10 lalu kembalikan ke 1")]
    public float speedMultiplier = 1f;

    public float Elapsed;
    public bool Finished;
    public System.Action OnShiftEnd;

    const float TotalGameMinutes = 480f; // 22.00 -> 06.00
    string lastPhase;

    public float GameMinutes => Mathf.Clamp01(Elapsed / shiftRealSeconds) * TotalGameMinutes;
    public bool IsFinal => GameMinutes >= 450f;

    public string TimeText
    {
        get
        {
            int total = 22 * 60 + Mathf.FloorToInt(GameMinutes);
            return ((total / 60) % 24).ToString("00") + "." + (total % 60).ToString("00");
        }
    }
    public string Phase
    {
        get
        {
            float g = GameMinutes;
            if (g < 120f) return "NORMAL";
            if (g < 240f) return "SUSPICIOUS";
            if (g < 360f) return "DANGEROUS";
            if (g < 450f) return "CRITICAL";
            return "FINAL";
        }
    }
    void Awake() { I = this; Elapsed = 0f; Finished = false; }
    void Update()
    {
        if (Finished) return;
        float dt = Time.deltaTime * speedMultiplier;
        Elapsed += dt;
        TaskBoard.Tick(dt);

        string p = Phase;
        if (p != lastPhase)
        {
            if (lastPhase != null) NightHUD.Say("Fase: " + p, 4f);
            lastPhase = p;
        }

        if (Elapsed >= shiftRealSeconds)
        {
            Finished = true;
            NightHUD.Say("Shift selesai.", 5f);
            if (OnShiftEnd != null) OnShiftEnd();
        }
    }
}