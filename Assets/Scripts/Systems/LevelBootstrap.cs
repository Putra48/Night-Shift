using UnityEngine;
using UnityEngine.SceneManagement;

// Memastikan komponen penting terpasang tiap kali scene level dimuat (dari menu maupun langsung dari scene).
public static class LevelBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Ensure();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;   // jaga-jaga kalau scene sebelumnya berhenti dalam keadaan pause
        Ensure();
    }

    static void Ensure()
    {
        // Hanya untuk scene level (punya ShiftClock)
        if (Object.FindFirstObjectByType<ShiftClock>() == null) return;

        // 1) Hiding spot: komponen PlayerHide harus ada di Player
        if (Object.FindFirstObjectByType<PlayerHide>() == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) p.AddComponent<PlayerHide>();
        }

        // 2) Layar hasil shift (Victory / Defeat saat HP 0)
        try
        {
            if (Object.FindFirstObjectByType(typeof(ShiftResult)) == null)
                new GameObject("ShiftResult").AddComponent(typeof(ShiftResult));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("LevelBootstrap: ShiftResult tidak bisa dipasang otomatis: " + e.Message);
        }

        // 3) Fenomena barang berpindah (F02): ditempel ke objek Fenomena
        if (Object.FindFirstObjectByType<ItemPhenomenon>() == null)
        {
            var lp = Object.FindFirstObjectByType<LightPhenomenon>();
            if (lp != null) lp.gameObject.AddComponent<ItemPhenomenon>();
        }

        // 4) Tutorial subtitle (hanya Level 1)
        if (GameSession.Level == 1 && Object.FindFirstObjectByType<LevelTutorial>() == null)
            new GameObject("LevelTutorial").AddComponent<LevelTutorial>();

        // 5) Pause (Esc) + mini map
        if (Object.FindFirstObjectByType<PauseMenu>() == null)
            new GameObject("PauseMenu").AddComponent<PauseMenu>();
    }
}