using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tombol percepat waktu di pojok kanan atas: 1x -> 2x -> 4x -> 8x -> 1x.
// Memakai Time.timeScale, jadi SEMUA ikut cepat: pemain, customer, entity, stamina, baterai, jam, fenomena.
// Dibuat otomatis di setiap scene yang punya ShiftClock (semua level dan mode), termasuk saat pindah dari menu.
public class SpeedButton : MonoBehaviour
{
    static readonly float[] kecepatan = { 1f, 2f, 4f, 8f };
    static float pilihan = 1f;   // kecepatan yang dipilih pemain

    Canvas canvas;
    Image latar;
    TextMeshProUGUI label;

    static readonly Color Oranye = new Color(0.96f, 0.62f, 0.07f);
    static readonly Color Gelap = new Color(0.07f, 0.07f, 0.10f, 0.88f);

    // Dijalankan sekali saat game mulai; setelah itu event sceneLoaded yang menangani tiap pindah scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Bootstrap();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Bootstrap();
    }

    static void Bootstrap()
    {
        pilihan = 1f;   // setiap scene baru mulai dari 1x
        if (FindFirstObjectByType<ShiftClock>() == null) return;
        if (FindFirstObjectByType<SpeedButton>() != null) return;
        new GameObject("SpeedButton").AddComponent<SpeedButton>();
    }

    void Awake()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        var canvasGo = new GameObject("SpeedCanvas", typeof(RectTransform), typeof(Canvas),
                                      typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;   // di bawah layar hasil (1000) dan jumpscare (32000)
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // tombol di pojok kanan atas
        var btnGo = new GameObject("Tombol", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(canvasGo.transform, false);
        var rt = btnGo.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-28f, -28f);
        rt.sizeDelta = new Vector2(190f, 64f);

        latar = btnGo.GetComponent<Image>();
        latar.color = Gelap;
        var btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = latar;
        btn.onClick.AddListener(Ganti);
        var warna = btn.colors;
        warna.highlightedColor = new Color(1f, 0.85f, 0.55f);
        warna.pressedColor = new Color(0.8f, 0.5f, 0.05f);
        btn.colors = warna;

        // garis oranye di kiri, senada dengan HUD
        var garisGo = new GameObject("Garis", typeof(RectTransform), typeof(Image));
        garisGo.transform.SetParent(btnGo.transform, false);
        var gr = garisGo.GetComponent<RectTransform>();
        gr.anchorMin = new Vector2(0f, 0f);
        gr.anchorMax = new Vector2(0f, 1f);
        gr.pivot = new Vector2(0f, 0.5f);
        gr.sizeDelta = new Vector2(6f, 0f);
        gr.anchoredPosition = Vector2.zero;
        var garis = garisGo.GetComponent<Image>();
        garis.color = Oranye;
        garis.raycastTarget = false;

        var txtGo = new GameObject("Teks", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(btnGo.transform, false);
        var tr = txtGo.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(14f, 0f); tr.offsetMax = Vector2.zero;
        label = txtGo.GetComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.fontSize = 28;
        label.raycastTarget = false;
    }

    void Update()
    {
        var clock = ShiftClock.I;
        if (clock == null) return;

        bool aktif = !ShiftResult.Ended && !clock.Finished;
        // Time.timeScale == 0 berarti game sedang pause: jangan disentuh
        bool tampil = aktif && Time.timeScale > 0f;
        if (canvas.enabled != tampil) canvas.enabled = tampil;
        if (!tampil) return;

        // Pause menu mengembalikan timeScale ke 1 saat resume; di sini kecepatan pilihan dipasang lagi.
        if (!Mathf.Approximately(Time.timeScale, pilihan)) Time.timeScale = pilihan;

        bool cepat = pilihan > 1.01f;
        label.text = "WAKTU  " + Mathf.RoundToInt(pilihan) + "x";
        label.color = cepat ? new Color(0.08f, 0.08f, 0.10f) : Oranye;
        latar.color = cepat ? Oranye : Gelap;
    }

    void Ganti()
    {
        for (int i = 0; i < kecepatan.Length; i++)
        {
            if (Mathf.Abs(kecepatan[i] - pilihan) < 0.01f)
            {
                pilihan = kecepatan[(i + 1) % kecepatan.Length];
                return;
            }
        }
        pilihan = kecepatan[0];
    }

    void OnDestroy()
    {
        // jangan bawa kecepatan ke scene lain (menu, level select)
        if (Time.timeScale > 1f) Time.timeScale = 1f;
    }
}