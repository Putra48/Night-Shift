using UnityEngine;

public class Door : MonoBehaviour
{
    [Header("Gambar (kosongkan Open Sprite = pintu hilang saat terbuka)")]
    public Sprite closedSprite;
    public Sprite openSprite;

    [Header("Tabrakan: aktif saat pintu tertutup")]
    public Collider2D blocker;

    [Header("Buka saat pemain dekat (pintu gudang)")]
    public bool openNearPlayer = false;
    public float openRadius = 2f;   

    [Header("Buka sendiri, hanya di mode Survival")]
    public bool randomOpenInSurvival = false;
    public Vector2 randomInterval = new Vector2(30f, 60f);
    public float randomOpenTime = 4f;

    public bool IsOpen { get; private set; }
    public bool Haunted { get; private set; }   // F03: terbuka sendiri sampai diperiksa

    SpriteRenderer sr;
    Transform player;
    bool manualOpen;
    float holdOpenUntil, nextRandom, suppressNearUntil;
    Bounds area;
    bool hasArea;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (blocker == null) blocker = GetComponent<Collider2D>();
        if (closedSprite == null && sr != null) closedSprite = sr.sprite;
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        nextRandom = Time.time + Random.Range(randomInterval.x, randomInterval.y);
        if (blocker != null) { area = blocker.bounds; hasArea = true; }
        Apply(false);
    }

    void Update()
    {
        if (randomOpenInSurvival && GameSession.Mode == "Survival" && Time.time >= nextRandom)
        {
            holdOpenUntil = Time.time + randomOpenTime;
            nextRandom = Time.time + Random.Range(randomInterval.x, randomInterval.y);
        }

        float jarak = player == null ? -1f
            : (hasArea ? Mathf.Sqrt(area.SqrDistance(player.position))
                       : Vector2.Distance(player.position, transform.position));
        bool near = openNearPlayer && player != null && Time.time >= suppressNearUntil &&
                    jarak <= openRadius;
        bool want = manualOpen || Haunted || near || Time.time < holdOpenUntil;
        if (want != IsOpen) Apply(want);
    }

    void Apply(bool open)
    {
        IsOpen = open;
        if (sr != null)
        {
            if (openSprite != null) sr.sprite = open ? openSprite : closedSprite;
            else sr.enabled = !open;
        }
        if (blocker != null) blocker.enabled = !open;
    }

    // Dipanggil dari script lain (misalnya saat pelanggan datang)
    public void Open() { manualOpen = true; }
    public void Close() { manualOpen = false; }
    public void OpenFor(float seconds) { holdOpenUntil = Time.time + seconds; }

    // Fenomena F03: pintu terbuka sendiri, tetap terbuka sampai Settle() dipanggil
    public void Haunt() { Haunted = true; }
    public void Settle()
    {
        Haunted = false;
        holdOpenUntil = 0f;
        suppressNearUntil = Time.time + 2.5f;   // beri waktu pintu terlihat menutup
    }

    [ContextMenu("Tes Buka")] void TestOpen() { OpenFor(3f); }

    void OnDrawGizmos()
    {
        if (!openNearPlayer) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(hasArea ? area.center : transform.position,
                            hasArea ? area.size + Vector3.one * openRadius * 2f
                                    : Vector3.one * openRadius * 2f);
    }
}