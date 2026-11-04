using UnityEngine;
using UnityEngine.SceneManagement;

public class ModeSelectMenu : MonoBehaviour
{
    [SerializeField] string levelSelectScene = "LevelSelect";
    [SerializeField] string backScene = "MainMenu";

    public void ChooseEkonomi()  { GoToLevelSelect("Ekonomi"); }
    public void ChooseSurvival() { GoToLevelSelect("Survival"); }
    void GoToLevelSelect(string mode)
    {
        GameSession.Mode = mode;
        if (Application.CanStreamedLevelBeLoaded(levelSelectScene))
            SceneManager.LoadScene(levelSelectScene);
        else
            Debug.LogWarning("Scene '" + levelSelectScene + "' belum ada di Build Profiles.");
    }
    public void Back() { SceneManager.LoadScene(backScene); }
}