using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    [Header("Kecepatan (unit/detik, 1 unit = 1 tile)")]
    public float walkSpeed = 3.2f;
    public float sprintMultiplier = 1.6f;

    // Tidak dipakai lagi (gambar diatur oleh CharacterAnimator), dibiarkan supaya Level1Builder tetap bisa dikompilasi.
    [HideInInspector] public Sprite spriteUp, spriteDown, spriteLeft, spriteRight;

    Rigidbody2D rb;
    SpriteRenderer sr;
    CharacterAnimator anim;
    Vector2 input;
    bool sprint;

    public bool IsMoving { get { return input.sqrMagnitude > 0.01f; } }
    public bool InputLocked { get; set; }
    public bool Sprinting { get { return sprint; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<CharacterAnimator>();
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
            input = Vector2.ClampMagnitude(input, 1f);

            bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            sprint = shift && input.sqrMagnitude > 0.01f
                     && PlayerVitals.Stamina > 0f && !PlayerVitals.SprintLocked;
        }

        if (anim != null)
        {
            anim.Velocity = rb.linearVelocity;
            anim.Reach = InputLocked;
        }
        else
        {
            sr.sortingOrder = Mathf.RoundToInt(-transform.position.y * 10f);
        }
    }

    void FixedUpdate()
    {
        float speed = walkSpeed * (sprint ? sprintMultiplier : 1f);
        rb.linearVelocity = input * speed;
    }
}