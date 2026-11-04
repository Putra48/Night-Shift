using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    [Header("Kecepatan (unit/detik, 1 unit = 1 tile)")]
    public float walkSpeed = 3.2f;
    public float sprintMultiplier = 1.6f;

    [Header("Sprite arah (diisi otomatis oleh Level1Builder)")]
    public Sprite spriteUp;
    public Sprite spriteDown;
    public Sprite spriteLeft;
    public Sprite spriteRight;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Vector2 input;
    bool sprint;

    public bool IsMoving { get { return input.sqrMagnitude > 0.01f; } }
    public bool InputLocked { get; set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        input = Vector2.zero;
        sprint = false;

        var kb = Keyboard.current;
        if (kb != null && !InputLocked)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
            sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            input = Vector2.ClampMagnitude(input, 1f);
        }

        UpdateFacing();
        // Objek yang lebih rendah di layar digambar di depan.
        sr.sortingOrder = Mathf.RoundToInt(-transform.position.y * 10f);
    }

    void FixedUpdate()
    {
        float speed = walkSpeed * (sprint ? sprintMultiplier : 1f);
        rb.linearVelocity = input * speed;
    }

    void UpdateFacing()
    {
        if (input.sqrMagnitude < 0.01f) return;

        Sprite s;
        if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
            s = input.x > 0f ? spriteRight : spriteLeft;
        else
            s = input.y > 0f ? spriteUp : spriteDown;

        if (s != null) sr.sprite = s;
    }
}
