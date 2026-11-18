using UnityEngine;
using UnityEngine.UI;

// Layar berkedip merah saat HP berkurang. Dibuat otomatis saat pertama dipakai.
public class DamageFlash : MonoBehaviour
{
    static DamageFlash inst;
    Image img;
    float a;

    public static void Show()
    {
        if (inst == null)
        {
            var go = new GameObject("DamageFlash", typeof(RectTransform), typeof(Canvas));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 900;

            var ig = new GameObject("Img", typeof(RectTransform), typeof(Image));
            ig.transform.SetParent(go.transform, false);
            var rt = ig.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var im = ig.GetComponent<Image>();
            im.color = new Color(0.8f, 0f, 0f, 0f);
            im.raycastTarget = false;

            inst = go.AddComponent<DamageFlash>();
            inst.img = im;
        }
        inst.a = 0.55f;
    }

    void Update()
    {
        if (img == null) return;
        a = Mathf.MoveTowards(a, 0f, Time.unscaledDeltaTime * 1.2f);
        img.color = new Color(0.8f, 0f, 0f, a);
    }
}