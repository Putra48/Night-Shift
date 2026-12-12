using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "Level1";

    [Tooltip("Boleh dikosongkan. Kalau kosong, panel dicari otomatis (PanelPengaturan yang punya skrip Pengaturan Panel).")]
    [SerializeField] GameObject panelPengaturan;

    GameObject pesanAktif;

    public void StartShift()
    {
        if (Application.CanStreamedLevelBeLoaded(gameScene))
            SceneManager.LoadScene(gameScene);
        else
            Debug.LogWarning("Scene '" + gameScene + "' belum ada di Build Profiles.");
    }

    public void OpenSettings()
    {
        // 1) pakai panel yang diseret di Inspector (kalau ada)
        if (panelPengaturan != null)
        {
            panelPengaturan.SetActive(true);
            return;
        }

        // 2) kalau kosong, cari otomatis, termasuk yang sedang dimatikan
        var panel = FindFirstObjectByType<PengaturanPanel>(FindObjectsInactive.Include);
        if (panel != null)
        {
            panel.gameObject.SetActive(true);
            return;
        }

        Debug.LogWarning("PanelPengaturan tidak ditemukan. Pastikan ada objek dengan skrip Pengaturan Panel di scene ini.");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        // Di browser, Application.Quit() tidak bekerja (game tampak membeku). Beri petunjuk saja.
        TampilkanPesan("Tutup tab browser untuk keluar dari game.");
#else
        Application.Quit();
#endif
    }

    // Pesan singkat di bawah layar, hilang sendiri setelah 3 detik
    void TampilkanPesan(string isi)
    {
        if (pesanAktif != null) Destroy(pesanAktif);

        var go = new GameObject("PesanMenu");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 7000;
        var sc = go.AddComponent<UnityEngine.UI.CanvasScaler>();
        sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;

        var teksGo = new GameObject("Teks", typeof(RectTransform));
        teksGo.transform.SetParent(go.transform, false);
        var rt = (RectTransform)teksGo.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 80f);
        rt.sizeDelta = new Vector2(1400f, 70f);

        var t = teksGo.AddComponent<TextMeshProUGUI>();
        t.text = isi;
        t.fontSize = 34f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 0.62f, 0.04f, 1f);
        t.raycastTarget = false;

        pesanAktif = go;
        Destroy(go, 3f);
    }
}