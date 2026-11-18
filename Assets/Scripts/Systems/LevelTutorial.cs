using System;
using System.Collections.Generic;
using UnityEngine;

// Tutorial terintegrasi Level 1 (GDD): subtitle yang muncul sesuai situasi, masing-masing sekali.
public class LevelTutorial : MonoBehaviour
{
    class Hint
    {
        public string text;
        public Func<bool> when;
        public float seconds = 6f;
        public bool done;
    }

    readonly List<Hint> hints = new List<Hint>();
    float t, nextAllowed = 2f;

    void Start()
    {
        Add("Shift pertama dimulai. Lihat daftar tugas di layar dan kerjakan satu per satu.",
            () => t > 3f);
        Add("Dekati objek tugas lalu TAHAN [E] sampai bar penuh. Kamu tidak bisa sprint saat bekerja.",
            () => TaskBoard.Tasks != null && TaskBoard.Tasks.Count > 0 && t > 10f);
        Add("Lampu berkedip atau mati! Tekan [F] untuk senter (arah mengikuti mouse), atau reset di PANEL BREAKER dengan TAHAN [E].",
            () => AnyZoneNotOn());
        Add("Senter menghabiskan baterai 1% per detik. Matikan kalau tidak diperlukan.",
            () => PlayerVitals.FlashlightOn);
        Add("Mulai terjadi hal aneh. Fenomena bisa palsu atau nyata. Periksa dengan TAHAN [E] untuk belajar membedakannya.",
            () => ShiftClock.I != null && ShiftClock.I.Phase != "NORMAL");
        Add("Ada sesuatu di kegelapan... Jauhi area gelap dan nyalakan lampu atau senter. TAHAN [E] di hiding spot untuk bersembunyi.",
            () => EntityAI.Instance != null && EntityAI.Instance.Current != EntityAI.State.Dormant);
        Add("Kamu bersembunyi. Kalau entity tidak melihatmu masuk, ia hanya memeriksa sebentar. Tekan [E] untuk keluar.",
            () => PlayerHide.IsHidden);
    }

    void Add(string text, Func<bool> when)
    {
        hints.Add(new Hint { text = text, when = when });
    }

    static bool AnyZoneNotOn()
    {
        foreach (var z in LightZone.All)
            if (z.Current != LightZone.State.On) return true;
        return false;
    }

    void Update()
    {
        if (ShiftResult.Ended) return;
        t += Time.deltaTime;
        if (t < nextAllowed) return;

        foreach (var h in hints)
        {
            if (h.done) continue;
            if (!h.when()) continue;
            h.done = true;
            NightHUD.Say(h.text, h.seconds);
            nextAllowed = t + h.seconds + 1f;
            break;
        }
    }
}