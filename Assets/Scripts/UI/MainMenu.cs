using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] string gameScene = "Level1";

    public void StartShift()
    {
        if (Application.CanStreamedLevelBeLoaded(gameScene))
            SceneManager.LoadScene(gameScene);
        else
            Debug.LogWarning("Scene '" + gameScene + "' belum ada di Build Profiles.");
    }

    public void OpenSettings()
    {
        Debug.Log("Pengaturan belum dibuat.");
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}