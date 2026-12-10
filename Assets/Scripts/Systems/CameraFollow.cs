using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 mapSize = new Vector2(30f, 18f);

    [Header("Ruang bawah tanah")]
    public Transform akarBawahTanah;                          // isi dengan objek Basement
    public Rect areaBawahTanah = new Rect(0f, 0f, 0f, 0f);    // diisi otomatis saat Play

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        HitungAreaBawahTanah();
    }

    // Batas ruang bawah tanah = gabungan semua gambar (lantai + dinding) di dalam Basement
    void HitungAreaBawahTanah()
    {
        if (akarBawahTanah == null) return;
        var rs = akarBawahTanah.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        areaBawahTanah = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
    }

    void LateUpdate()
    {
        if (target == null) return;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float ox = 0f, oy = 0f, sx = mapSize.x, sy = mapSize.y;
        Rect b = areaBawahTanah;
        if (b.width > 0f && b.Contains(target.position))
        {
            ox = b.x; oy = b.y; sx = b.width; sy = b.height;
        }

        float x = sx <= halfW * 2f
            ? ox + sx * 0.5f
            : Mathf.Clamp(target.position.x, ox + halfW, ox + sx - halfW);

        float y = sy <= halfH * 2f
            ? oy + sy * 0.5f
            : Mathf.Clamp(target.position.y + 0.75f, oy + halfH, oy + sy - halfH);

        transform.position = new Vector3(x, y, -10f);
    }
}