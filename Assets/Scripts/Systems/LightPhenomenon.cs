using System.Collections.Generic;
using UnityEngine;

// Fenomena F01: lampu zona berkedip 4-6 detik, lalu mati (nyata) atau normal lagi (palsu).
// Frekuensi mengikuti tabel fase di GDD.
// R07: zona yang benar-benar mati lalu dinyalakan lagi (reset breaker) = fenomena nyata diperiksa -> kehadiran entity +25.
// F08 (Level 3): breaker trip, selalu nyata, mematikan sebagian atau semua zona milik satu panel.
public class LightPhenomenon : MonoBehaviour
{
    [Header("Tes cepat (saat Play)")]
    public bool triggerRealNow;
    public bool triggerFakeNow;
    public bool triggerBreakerTripNow;

    float timer;
    float tripTimer;
    float lastTrip = -100f;
    readonly Dictionary<LightZone, LightZone.State> last = new Dictionary<LightZone, LightZone.State>();

    // Peluang fenomena nyata per fase (GDD). Dipakai juga oleh DoorPhenomenon dan ItemPhenomenon.
    public static float RealChance(string phase)
    {
        switch (phase)
        {
            case "NORMAL":     return 0f;
            case "SUSPICIOUS": return 0.5f;
            case "DANGEROUS":  return 0.7f;
            default:           return 0.85f;
        }
    }

    void Start()
    {
        timer = Random.Range(40f, 60f);
        tripTimer = Random.Range(100f, 140f);
        if (GetComponent<DoorPhenomenon>() == null) gameObject.AddComponent<DoorPhenomenon>();   // F03
    }

    void OnEnable() { LightZone.OnZoneOff += HandleOff; }
    void OnDisable() { LightZone.OnZoneOff -= HandleOff; }

    void HandleOff(LightZone z)
    {
        // saat breaker trip, pesan ringkasnya sudah ditampilkan sekali (lihat TripBreaker)
        if (Time.time - lastTrip < 4f) return;

        string panel = z.breakerGroup == 2 ? "panel breaker (basement)" : "panel breaker (gudang)";
        NightHUD.Say("Lampu " + z.zoneName + " mati! Reset di " + panel + " atau pakai senter [F].", 5f);
    }

    void Update()
    {
        var clock = ShiftClock.I;
        if (clock == null || clock.Finished || ShiftResult.Ended) return;

        TrackReset();

        if (triggerRealNow) { triggerRealNow = false; Trigger(true); }
        if (triggerFakeNow) { triggerFakeNow = false; Trigger(false); }
        if (triggerBreakerTripNow) { triggerBreakerTripNow = false; TripBreaker(); }

        UpdateBreakerTrip(clock);

        timer -= Time.deltaTime * clock.speedMultiplier;
        if (timer > 0f) return;

        float min, max;
        int maxActive;
        switch (clock.Phase)
        {
            case "NORMAL":     min = 60f; max = 90f; maxActive = 1; break;
            case "SUSPICIOUS": min = 40f; max = 60f; maxActive = 2; break;
            case "DANGEROUS":  min = 25f; max = 40f; maxActive = 2; break;
            default:           min = 15f; max = 25f; maxActive = 3; break;
        }
        timer = Random.Range(min, max);

        if (ActiveCount() >= maxActive) return;
        Trigger(Random.value < RealChance(clock.Phase));
    }

    // F08: hanya Level 3, mulai fase Suspicious, makin sering di fase berikutnya (GDD)
    void UpdateBreakerTrip(ShiftClock clock)
    {
        if (GameSession.Level < 3) return;
        if (clock.Phase == "NORMAL") return;

        tripTimer -= Time.deltaTime * clock.speedMultiplier;
        if (tripTimer > 0f) return;

        float min, max;
        switch (clock.Phase)
        {
            case "SUSPICIOUS": min = 100f; max = 140f; break;
            case "DANGEROUS":  min = 70f;  max = 100f; break;
            default:           min = 45f;  max = 70f;  break;   // Critical dan Final
        }
        tripTimer = Random.Range(min, max);

        // jangan memicu kalau hampir semua zona sudah mati
        if (ActiveCount() >= Mathf.Max(1, LightZone.All.Count - 1)) return;
        TripBreaker();
    }

    // Zona Off -> On = pemain mereset breaker untuk fenomena nyata (R07)
    void TrackReset()
    {
        foreach (var z in LightZone.All)
        {
            LightZone.State prev;
            if (!last.TryGetValue(z, out prev)) prev = z.Current;
            if (prev == LightZone.State.Off && z.Current == LightZone.State.On)
                EntityAI.AddPresence(25f);
            last[z] = z.Current;
        }
    }

    int ActiveCount()
    {
        int n = 0;
        foreach (var z in LightZone.All) if (z.Current != LightZone.State.On) n++;
        return n;
    }

    void Trigger(bool real)
    {
        var free = new List<LightZone>();
        foreach (var z in LightZone.All) if (z.Current == LightZone.State.On) free.Add(z);
        if (free.Count == 0) return;

        var pick = free[Random.Range(0, free.Count)];
        pick.StartFlicker(Random.Range(4f, 6f), real);
        if (real) ShiftStats.PhenomenaTotal++;
        NightHUD.Say("Lampu " + pick.zoneName + " berkedip...", 3f);
    }

    // F08: satu panel trip. 60% Panel 1 (gudang), 30% Panel 2 (basement), 10% semua panel.
    // Kadang hanya sebagian zona milik panel itu yang mati (GDD: "bisa hanya memengaruhi sebagian zona").
    void TripBreaker()
    {
        int r = Random.Range(0, 10);
        int grup = r < 6 ? 1 : (r < 9 ? 2 : 0);

        var target = new List<LightZone>();
        foreach (var z in LightZone.All)
            if (z.Current == LightZone.State.On && (grup == 0 || z.breakerGroup == grup)) target.Add(z);

        // belum ada zona yang diberi grup: pakai semua zona yang masih menyala
        if (target.Count == 0 && grup != 0)
        {
            grup = 0;
            foreach (var z in LightZone.All) if (z.Current == LightZone.State.On) target.Add(z);
        }
        if (target.Count == 0) return;

        // 40%: hanya sebagian zona (sekitar setengah)
        if (grup != 0 && target.Count > 1 && Random.value < 0.4f)
        {
            int buang = target.Count / 2;
            for (int i = 0; i < buang; i++) target.RemoveAt(Random.Range(0, target.Count));
        }

        lastTrip = Time.time;
        foreach (var z in target) z.StartFlicker(Random.Range(1.2f, 2.2f), true);
        ShiftStats.PhenomenaTotal++;

        string panel = grup == 2 ? "Panel basement" : grup == 1 ? "Panel gudang" : "Semua panel";
        NightHUD.Say("BREAKER TRIP! " + panel + ". Reset di panel breaker.", 5f);
    }
}