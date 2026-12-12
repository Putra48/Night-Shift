using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Logika panel Pengaturan (UI disusun manual di editor).
// Pasang di objek panel, lalu seret slider, teks persen, dan toggle ke kolomnya.
public class PengaturanPanel : MonoBehaviour
{
    [Header("Slider (nilai 0 sampai 1)")]
    public Slider sliderUtama;
    public Slider sliderEfek;
    public Slider sliderMusik;

    [Header("Teks persen di sebelah slider (boleh kosong)")]
    public TextMeshProUGUI persenUtama;
    public TextMeshProUGUI persenEfek;
    public TextMeshProUGUI persenMusik;

    [Header("Layar penuh (boleh kosong)")]
    public Toggle toggleLayarPenuh;

    [Header("Bunyi contoh saat slider dilepas")]
    public string suaraContoh = "sfx_pintu_buka";

    float awalUtama, awalEfek, awalMusik;
    bool awalLayarPenuh;
    bool terpasang;

    void Awake()
    {
        Pasang();
    }

    void OnEnable()
    {
        Pasang();

        // simpan nilai awal supaya tombol Batal bisa mengembalikan
        awalUtama = AudioManager.VolumeUtama;
        awalEfek = AudioManager.VolumeEfek;
        awalMusik = AudioManager.VolumeMusik;
        awalLayarPenuh = Screen.fullScreen;

        Isi(sliderUtama, persenUtama, awalUtama);
        Isi(sliderEfek, persenEfek, awalEfek);
        Isi(sliderMusik, persenMusik, awalMusik);
        if (toggleLayarPenuh != null) toggleLayarPenuh.SetIsOnWithoutNotify(awalLayarPenuh);
    }

    void Pasang()
    {
        if (terpasang) return;
        terpasang = true;

        if (sliderUtama != null)
        {
            sliderUtama.minValue = 0f; sliderUtama.maxValue = 1f;
            sliderUtama.onValueChanged.AddListener(v => { AudioManager.VolumeUtama = v; Teks(persenUtama, v); });
            BunyiSaatDilepas(sliderUtama);
        }
        if (sliderEfek != null)
        {
            sliderEfek.minValue = 0f; sliderEfek.maxValue = 1f;
            sliderEfek.onValueChanged.AddListener(v => { AudioManager.VolumeEfek = v; Teks(persenEfek, v); });
            BunyiSaatDilepas(sliderEfek);
        }
        if (sliderMusik != null)
        {
            sliderMusik.minValue = 0f; sliderMusik.maxValue = 1f;
            sliderMusik.onValueChanged.AddListener(v => { AudioManager.VolumeMusik = v; Teks(persenMusik, v); });
        }
        if (toggleLayarPenuh != null)
            toggleLayarPenuh.onValueChanged.AddListener(v => Screen.fullScreen = v);
    }

    static void Isi(Slider s, TextMeshProUGUI t, float nilai)
    {
        if (s != null) s.SetValueWithoutNotify(nilai);
        Teks(t, nilai);
    }

    static void Teks(TextMeshProUGUI t, float nilai)
    {
        if (t != null) t.text = Mathf.RoundToInt(nilai * 100f) + "%";
    }

    void BunyiSaatDilepas(Slider s)
    {
        var et = s.gameObject.GetComponent<EventTrigger>();
        if (et == null) et = s.gameObject.AddComponent<EventTrigger>();
        var e = new EventTrigger.Entry();
        e.eventID = EventTriggerType.PointerUp;
        e.callback.AddListener(_ => { if (!string.IsNullOrEmpty(suaraContoh)) AudioManager.Efek(suaraContoh); });
        et.triggers.Add(e);
    }

    // ---------- dipanggil dari tombol (OnClick) ----------
    public void Simpan()
    {
        PlayerPrefs.Save();
        Tutup();
    }

    public void Batal()
    {
        AudioManager.VolumeUtama = awalUtama;
        AudioManager.VolumeEfek = awalEfek;
        AudioManager.VolumeMusik = awalMusik;
        if (Screen.fullScreen != awalLayarPenuh) Screen.fullScreen = awalLayarPenuh;
        Tutup();
    }

    public void Tutup()
    {
        gameObject.SetActive(false);
    }
}