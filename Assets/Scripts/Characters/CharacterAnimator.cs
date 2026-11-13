using UnityEngine;

// Mengganti gambar karakter sesuai arah dan gerakan: diam, jalan (2 langkah), dan "meraih" (interaksi).
// Dipakai oleh pemain dan pelanggan.
[RequireComponent(typeof(SpriteRenderer))]
public class CharacterAnimator : MonoBehaviour
{
    [System.Serializable]
    public class DirSprites
    {
        public Sprite idle, walk1, walk2, reach;
    }

    public DirSprites down = new DirSprites();
    public DirSprites up = new DirSprites();
    public DirSprites left = new DirSprites();
    public DirSprites right = new DirSprites();

    public float framesPerSecond = 8f;
    public float referenceSpeed = 3.2f;
    public bool autoSortOrder = true;

    // Diisi oleh script yang menggerakkan karakter
    public Vector2 Velocity { get; set; }
    public bool Reach { get; set; }
    public Vector2 Facing { get { return facing; } }

    SpriteRenderer sr;
    Vector2 facing = Vector2.down;
    float t;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void Face(Vector2 dir)
    {
        if (dir.sqrMagnitude > 0.0001f) facing = dir;
    }

    DirSprites SetFor(Vector2 dir)
    {
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y)) return dir.x > 0f ? right : left;
        return dir.y > 0f ? up : down;
    }

    void LateUpdate()
    {
        bool moving = Velocity.sqrMagnitude > 0.01f;
        if (moving) facing = Velocity;

        DirSprites set = SetFor(facing);
        Sprite s = set.idle;

        if (moving)
        {
            float speedFactor = Mathf.Clamp(Velocity.magnitude / referenceSpeed, 0.6f, 1.8f);
            t += Time.deltaTime * framesPerSecond * speedFactor;
            int step = Mathf.FloorToInt(t) % 4;
            s = step == 1 ? set.walk1 : (step == 3 ? set.walk2 : set.idle);
        }
        else
        {
            t = 0f;
            if (Reach && set.reach != null) s = set.reach;
        }

        if (s != null) sr.sprite = s;
        if (autoSortOrder) sr.sortingOrder = Mathf.RoundToInt(-transform.position.y * 10f);
    }
}
