using System.Collections.Generic;
using UnityEngine;

// Fenomena F01: lampu zona berkedip 4-6 detik, lalu mati (nyata) atau normal lagi (palsu).
// Frekuensi mengikuti tabel fase di GDD.
// R07: zona yang benar-benar mati lalu dinyalakan lagi (reset breaker) = fenomena nyata diperiksa -> kehadiran entity +25.
public class LightPhenomenon : MonoBehaviour
{
    [Header("Tes cepat (saat Play)")]
    public bool triggerRealNow;
    public bool triggerFakeNow;

    float timer;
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
        if (GetComponent<DoorPhenomenon>() == null) gameObject.AddComponent<DoorPhenomenon>();   // F03
    }

    void OnEnable() { LightZone.OnZoneOff += HandleOff; }
    void OnDisable() { LightZone.OnZoneOff -= HandleOff; }

    void HandleOff(LightZone z)
    {
        NightHUD.Say("Lampu " + z.zoneName + " mati! Reset di panel breaker (gudang) atau pakai senter [F].", 5f);
    }

    void Update()
    {
        var clock = ShiftClock.I;
        if (clock == null || clock.Finished || ShiftResult.Ended) return;

        TrackReset();

        if (triggerRealNow) { triggerRealNow = false; Trigger(true); }
        if (triggerFakeNow) { triggerFakeNow = false; Trigger(false); }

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
}