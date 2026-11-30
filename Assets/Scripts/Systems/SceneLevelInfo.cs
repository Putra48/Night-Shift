using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class SceneLevelInfo : MonoBehaviour
{
    public int level = 2;
    public string paksaMode = "";

    void Awake()
    {
        GameSession.Level = level;
        if (!string.IsNullOrEmpty(paksaMode)) GameSession.Mode = paksaMode;
    }
}