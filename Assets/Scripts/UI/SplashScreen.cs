using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SplashScreen : MonoBehaviour
{
    [SerializeField] CanvasGroup canvasGroup;
    [SerializeField] TMP_Text promptText;
    [SerializeField] string nextScene = "MainMenu";
    [SerializeField] float fadeInTime = 1.5f;
    [SerializeField] float fadeOutTime = 0.6f;
    [SerializeField] float blinkSpeed = 2f;

    bool ready;
    bool leaving;

    IEnumerator Start()
    {
        canvasGroup.alpha = 0f;
        for (float t = 0; t < fadeInTime; t += Time.deltaTime)
        {
            canvasGroup.alpha = t / fadeInTime;
            yield return null;
        }
        canvasGroup.alpha = 1f;
        ready = true;
    }

    void Update()
    {
        if (!ready) return;

        promptText.alpha = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.time * blinkSpeed));

        if (leaving) return;
        bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                    || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        if (pressed) StartCoroutine(Leave());
    }

    IEnumerator Leave()
    {
        leaving = true;
        for (float t = 0; t < fadeOutTime; t += Time.deltaTime)
        {
            canvasGroup.alpha = 1f - t / fadeOutTime;
            yield return null;
        }
        SceneManager.LoadScene(nextScene);
    }
}