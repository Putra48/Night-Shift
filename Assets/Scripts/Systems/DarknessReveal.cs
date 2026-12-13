using UnityEngine;
using UnityEngine.InputSystem;

// Pasang di Player. Membuat "lubang" di overlay gelap:
// - kerucut senter (kerucut 90 derajat, radius 4 tile), hanya saat senter menyala
// - lingkaran kecil di sekitar karakter (opsional): isi Ambient Radius = 0 untuk mematikannya,
//   supaya di zona gelap hanya sorot senter yang terlihat.
public class DarknessReveal : MonoBehaviour
{
    [Tooltip("0 = tanpa lingkaran di sekitar pemain (hanya sorot senter). Isi 0.5 sampai 1.6 kalau mau ada cahaya kecil.")]
    public float ambientRadius = 0f;
    public float coneRadius = 4f;
    public float coneAngle = 90f;
    public Vector2 originOffset = new Vector2(0f, 0.6f);

    Transform ambient, cone;
    Camera cam;

    void Start()
    {
        cam = Camera.main;

        // lingkaran hanya dibuat kalau radiusnya lebih dari 0 (0 membuat sprite rusak)
        if (ambientRadius > 0.01f)
        {
            var a = new GameObject("RevealLingkaran");
            a.transform.SetParent(transform, false);
            a.transform.localPosition = originOffset;
            var am = a.AddComponent<SpriteMask>();
            am.sprite = MakeCircle(ambientRadius, 128);
            am.alphaCutoff = 0.2f;
            ambient = a.transform;
        }

        var c = new GameObject("RevealKerucut");
        c.transform.SetParent(transform, false);
        c.transform.localPosition = originOffset;
        var cm = c.AddComponent<SpriteMask>();
        cm.sprite = MakeCone(coneRadius, coneAngle);
        cm.alphaCutoff = 0.2f;
        cone = c.transform;
        cone.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (cone == null) return;

        bool on = PlayerVitals.FlashlightOn && PlayerVitals.Battery > 0f;
        if (cone.gameObject.activeSelf != on) cone.gameObject.SetActive(on);
        if (!on) return;

        if (cam == null) cam = Camera.main;
        var mouse = Mouse.current;
        if (cam == null || mouse == null) return;

        Vector2 sp = mouse.position.ReadValue();
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -cam.transform.position.z));
        Vector2 dir = (Vector2)w - (Vector2)cone.position;
        if (dir.sqrMagnitude > 0.0001f)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            cone.rotation = Quaternion.Euler(0f, 0f, ang);
        }
    }

    static Sprite MakeCircle(float radiusUnits, int px)
    {
        var tex = new Texture2D(px, px, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float c = (px - 1) / 2f;
        for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, d <= px * 0.5f ? 1f : 0f));
            }
        tex.Apply();
        float ppu = px / (radiusUnits * 2f);
        return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), ppu);
    }

    // Kerucut menghadap atas, ujung (apex) di tengah-bawah gambar.
    static Sprite MakeCone(float radiusUnits, float angleDeg)
    {
        int w = 256, h = 128;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float half = angleDeg * 0.5f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x + 0.5f - w * 0.5f;
                float dy = y + 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(Mathf.Abs(dx), dy) * Mathf.Rad2Deg;
                bool inside = dist <= w * 0.5f && ang <= half;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, inside ? 1f : 0f));
            }
        tex.Apply();
        float ppu = w / (radiusUnits * 2f);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), ppu);
    }
}