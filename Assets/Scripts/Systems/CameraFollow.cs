using UnityEngine;
using UnityEngine.SceneManagement;

// Kamera mengikuti pemain, dibatasi di dalam peta.
// - Batas peta: Map Origin (pojok kiri-bawah) dan Map Size.
// - Level 3: batas dihitung otomatis dari gambar-gambar di dalam objek "Map" (tanpa perlu mengisi apa pun).
// - Level 3: kalau pemain di dalam ruang bawah tanah, kamera dibatasi di ruangan itu.
public class CameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Batas peta")]
    [Tooltip("Pojok kiri-bawah peta di dunia. Level 1 dan 2 biasanya (0, 0).")]
    public Vector2 mapOrigin = Vector2.zero;
    public Vector2 mapSize = new Vector2(48f, 28f);

    [Header("Hitung batas otomatis dari gambar-gambar peta")]
    [Tooltip("Objek 'Map'. Kalau kosong di Level 3, dicari otomatis berdasarkan namanya.")]
    public Transform akarPeta;
    [Tooltip("Centang = batas dihitung ulang tiap Play (semua level).")]
    public bool hitungOtomatis = false;
    [Tooltip("Level 3 selalu menghitung batas otomatis. Hilangkan centang untuk memakai angka manual.")]
    public bool otomatisDiLevel3 = true;
    [Tooltip("Positif = batas diperlebar, negatif = dipersempit (satuan tile).")]
    public float kelonggaran = 0f;

    [Header("Ruang bawah tanah (Level 3)")]
    public Transform akarBawahTanah;
    public Rect areaBawahTanah;     // diisi otomatis saat Play

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (target == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) target = p.transform;
        }

        bool level3 = SceneManager.GetActiveScene().name.StartsWith("Level3");
        if (level3 && otomatisDiLevel3 && akarPeta == null)
        {
            var m = GameObject.Find("Map");
            if (m != null) akarPeta = m.transform;
        }

        if (hitungOtomatis || (level3 && otomatisDiLevel3)) HitungBatasPeta();
        HitungAreaBawahTanah();

        Debug.Log("[Kamera] Batas peta dipakai: origin (" + mapOrigin.x.ToString("0.##") + ", " + mapOrigin.y.ToString("0.##") +
                  "), ukuran " + mapSize.x.ToString("0.##") + " x " + mapSize.y.ToString("0.##"));
    }

    // Batas peta = gabungan semua gambar di dalam akarPeta (tanpa ruang bawah tanah)
    [ContextMenu("Hitung batas dari Peta")]
    void HitungBatasPeta()
    {
        if (akarPeta == null)
        {
            Debug.LogWarning("[Kamera] Akar Peta kosong dan objek bernama 'Map' tidak ditemukan. Seret objek peta ke kolom Akar Peta.");
            return;
        }

        bool ada = false;
        Bounds bb = new Bounds();
        foreach (var r in akarPeta.GetComponentsInChildren<Renderer>(false))
        {
            if (akarBawahTanah != null && r.transform.IsChildOf(akarBawahTanah)) continue;
            if (!ada) { bb = r.bounds; ada = true; }
            else bb.Encapsulate(r.bounds);
        }
        if (!ada)
        {
            Debug.LogWarning("[Kamera] Tidak ada gambar di dalam '" + akarPeta.name + "'.");
            return;
        }

        mapOrigin = new Vector2(bb.min.x - kelonggaran, bb.min.y - kelonggaran);
        mapSize = new Vector2(bb.size.x + kelonggaran * 2f, bb.size.y + kelonggaran * 2f);
#if UNITY_EDITOR
        if (!Application.isPlaying) UnityEditor.EditorUtility.SetDirty(this);
#endif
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
        if (cam == null) cam = GetComponent<Camera>();

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        Vector2 o = mapOrigin, s = mapSize;
        Rect b = areaBawahTanah;
        if (b.width > 0f && b.Contains(target.position))
        {
            o = b.position; s = b.size;
        }

        // peta lebih kecil dari layar: kamera diam di tengah peta
        float x = s.x <= halfW * 2f
            ? o.x + s.x * 0.5f
            : Mathf.Clamp(target.position.x, o.x + halfW, o.x + s.x - halfW);

        float y = s.y <= halfH * 2f
            ? o.y + s.y * 0.5f
            : Mathf.Clamp(target.position.y + 0.75f, o.y + halfH, o.y + s.y - halfH);

        transform.position = new Vector3(x, y, -10f);
    }

    // Kotak hijau = batas peta, kotak biru = batas ruang bawah tanah (hanya di Scene view)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.9f);
        Gizmos.DrawWireCube(new Vector3(mapOrigin.x + mapSize.x * 0.5f, mapOrigin.y + mapSize.y * 0.5f, 0f),
                            new Vector3(mapSize.x, mapSize.y, 0f));
        if (areaBawahTanah.width > 0f)
        {
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.9f);
            Gizmos.DrawWireCube(new Vector3(areaBawahTanah.center.x, areaBawahTanah.center.y, 0f),
                                new Vector3(areaBawahTanah.width, areaBawahTanah.height, 0f));
        }
    }
}