using UnityEngine;
using UnityEngine.InputSystem;

// Pasang di Player. Membuat "lubang" di overlay gelap hanya berupa kerucut senter
// (kerucut 90 derajat, radius 4 tile). Tidak ada lingkaran di sekitar karakter, di semua level dan mode.
public class DarknessReveal : MonoBehaviour
{
    [HideInInspector] public float ambientRadius = 0f;   // tidak dipakai lagi (dibiarkan supaya scene lama tidak error)
    public float coneRadius = 4f;
    public float coneAngle = 90f;
    public Vector2 originOffset = new Vector2(0f, 0.6f);

    Transform cone;
    Camera cam;

    void Start()
    {
        cam = Camera.main;

        // buang sisa lingkaran kalau ada (misalnya dari versi lama yang tersimpan di prefab)
        foreach (Transform child in transform)
            if (child.name == "RevealLingkaran") Destroy(child.gameObject);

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