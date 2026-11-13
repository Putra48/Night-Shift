using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public static class HudBuilder
{
    static readonly Color PanelCol = new Color(0f, 0f, 0f, 0.55f);

    [MenuItem("Night Shift/Buat HUD (Canvas)")]
    static void Build()
    {
        var old = GameObject.Find("HUD");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var canvasGO = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Buat HUD");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var hud = canvasGO.AddComponent<NightHUD>();

        if (Object.FindFirstObjectByType<ShiftClock>() == null)
        {
            var c = new GameObject("ShiftClock");
            c.AddComponent<ShiftClock>();
            Undo.RegisterCreatedObjectUndo(c, "ShiftClock");
        }

        Color orange = new Color(1f, 0.72f, 0.29f);
        Vector2 TL = new Vector2(0f, 1f), BL = new Vector2(0f, 0f);
        Vector2 BR = new Vector2(1f, 0f), BC = new Vector2(0.5f, 0f);
        Vector2 C = new Vector2(0.5f, 0.5f);

        // Jam, skor, fase
        var top = Box(canvasGO.transform, "PanelJam", TL, new Vector2(16, -16), new Vector2(270, 96));
        hud.clockText = Txt(top, "Jam", "22.00", 44, TextAlignmentOptions.TopLeft, Color.white, TL, new Vector2(12, -6), new Vector2(150, 52));
        hud.scoreText = Txt(top, "Skor", "Skor 0", 20, TextAlignmentOptions.TopLeft, orange, TL, new Vector2(165, -20), new Vector2(100, 28));
        hud.phaseText = Txt(top, "Fase", "Fase: NORMAL", 16, TextAlignmentOptions.TopLeft, Color.white, TL, new Vector2(12, -64), new Vector2(240, 24));

        // Daftar tugas
        var tugas = Box(canvasGO.transform, "PanelTugas", TL, new Vector2(16, -120), new Vector2(340, 150));
        hud.taskText = Txt(tugas, "Teks", "", 16, TextAlignmentOptions.TopLeft, Color.white, TL, new Vector2(10, -8), new Vector2(320, 134));

        // Bar kiri bawah
        Bar(canvasGO.transform, "Senter", new Vector2(16, 70), orange, out hud.batteryFill, out hud.batteryLabel);
        Bar(canvasGO.transform, "HP", new Vector2(16, 43), new Color(0.85f, 0.2f, 0.2f), out hud.hpFill, out hud.hpLabel);
        Bar(canvasGO.transform, "Stamina", new Vector2(16, 16), new Color(0.3f, 0.75f, 0.4f), out hud.staminaFill, out hud.staminaLabel);

        // Subtitle tengah bawah
        var sub = Box(canvasGO.transform, "Subtitle", BC, new Vector2(0, 24), new Vector2(640, 34));
        hud.subtitleBox = sub.gameObject;
        hud.subtitleText = Txt(sub, "Teks", "", 18, TextAlignmentOptions.Center, Color.white, C, Vector2.zero, new Vector2(620, 30));

        // Slot item kanan bawah
        var q = Box(canvasGO.transform, "SlotQ", BR, new Vector2(-86, 16), new Vector2(64, 56));
        hud.p3kText = Txt(q, "Teks", "[Q] P3K\n0", 14, TextAlignmentOptions.Center, Color.white, C, Vector2.zero, new Vector2(60, 52));
        var r = Box(canvasGO.transform, "SlotR", BR, new Vector2(-16, 16), new Vector2(64, 56));
        hud.spareText = Txt(r, "Teks", "[R] Baterai\n0", 12, TextAlignmentOptions.Center, Color.white, C, Vector2.zero, new Vector2(60, 52));

        Selection.activeGameObject = canvasGO;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("HUD dibuat. Tekan Ctrl+S lalu Play.");
    }

    static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = PanelCol; img.raycastTarget = false;
        return rt;
    }

    static TMP_Text Txt(Transform parent, string name, string text, int size, TextAlignmentOptions align,
                        Color col, Vector2 anchor, Vector2 pos, Vector2 sz)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = sz;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.alignment = align; t.color = col;
        t.raycastTarget = false;
        return t;
    }

    static void Bar(Transform parent, string name, Vector2 pos, Color col, out RectTransform fill, out TMP_Text label)
    {
        var bg = Box(parent, "Bar" + name, new Vector2(0, 0), pos, new Vector2(240, 20));
        var fgo = new GameObject("Isi", typeof(RectTransform), typeof(Image));
        fgo.transform.SetParent(bg, false);
        fill = fgo.GetComponent<RectTransform>();
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(2, 2); fill.offsetMax = new Vector2(-2, -2);
        var img = fgo.GetComponent<Image>();
        img.color = col; img.raycastTarget = false;
        label = Txt(bg, "Label", name, 13, TextAlignmentOptions.MidlineLeft, Color.white,
                    new Vector2(0, 0), new Vector2(6, 0), new Vector2(228, 20));
    }
}