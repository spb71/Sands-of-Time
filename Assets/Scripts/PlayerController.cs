using UnityEngine;

// The beetle. Stays in place horizontally; the world scrolls past it.
// Space / W / Up = jump (hold for a higher jump). S / Down = duck (or fast-fall in the air).
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [Header("Jumping")]
    public float jumpVelocity = 13f;
    [Tooltip("Extra gravity while falling, for a snappy arcade jump.")]
    public float fallMultiplier = 2.5f;
    [Tooltip("Extra gravity when jump is released early (short hop).")]
    public float lowJumpMultiplier = 2f;
    public float fastFallVelocity = -20f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.15f;
    public LayerMask groundLayer;

    [Header("Ducking")]
    public Vector2 duckColliderSize = new Vector2(1f, 0.5f);

    [Header("Getting Hit")]
    public float invulnerableTime = 1.5f;
    public float flashRate = 12f;

    [Header("Audio (optional)")]
    public AudioSource sfxSource;
    public AudioClip jumpClip;
    public AudioClip hitClip;

    public BoxCollider2D Collider { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool IsDucking { get; private set; }

    Rigidbody2D rb;
    SpriteRenderer sr;
    Animator anim;
    Vector2 standSize, standOffset;
    float invulnTimer;

    static readonly int GroundedHash = Animator.StringToHash("Grounded");
    static readonly int DuckingHash = Animator.StringToHash("Ducking");
    static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody2D>();
        Collider = GetComponent<BoxCollider2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();
        standSize = Collider.size;
        standOffset = Collider.offset;
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying)
        {
            if (sr != null) sr.enabled = true;
            return;
        }
        if (Time.frameCount == gm.StartFrame) return;

        IsGrounded = groundCheck != null &&
                     Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        bool jumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        bool jumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool duckHeld = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

        // Dazed right after a stumble: no jumping until the beetle gets moving again.
        if (DifficultyDirector.Instance != null && DifficultyDirector.Instance.IsStunned)
            jumpPressed = false;

        if (jumpPressed && IsGrounded && !IsDucking)
        {
            rb.linearVelocity = new Vector2(0f, jumpVelocity);
            Play(jumpClip);
        }

        SetDuck(duckHeld && IsGrounded);

        if (duckHeld && !IsGrounded && rb.linearVelocity.y > fastFallVelocity)
            rb.linearVelocity = new Vector2(0f, fastFallVelocity);

        // Arcade-style gravity: fall faster, short hop if jump released early.
        float g = Physics2D.gravity.y * rb.gravityScale;
        if (rb.linearVelocity.y < 0f)
            rb.linearVelocity += Vector2.up * g * (fallMultiplier - 1f) * Time.deltaTime;
        else if (rb.linearVelocity.y > 0f && !jumpHeld)
            rb.linearVelocity += Vector2.up * g * (lowJumpMultiplier - 1f) * Time.deltaTime;

        // Flash while invulnerable after a hit.
        if (invulnTimer > 0f)
        {
            invulnTimer -= Time.deltaTime;
            if (sr != null)
                sr.enabled = invulnTimer <= 0f || Mathf.Repeat(invulnTimer * flashRate, 1f) > 0.5f;
        }

        UpdateAnimator();
    }

    void SetDuck(bool duck)
    {
        if (duck == IsDucking) return;
        IsDucking = duck;
        if (duck)
        {
            Collider.size = duckColliderSize;
            // Keep the bottom of the collider on the ground.
            Collider.offset = new Vector2(standOffset.x, standOffset.y - (standSize.y - duckColliderSize.y) / 2f);
        }
        else
        {
            Collider.size = standSize;
            Collider.offset = standOffset;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;

        var obstacle = other.GetComponent<Obstacle>();
        if (obstacle == null) return;

        obstacle.MarkHit();
        if (invulnTimer > 0f) return;

        // Stumble: knocked back, brief stop, then speed back up.
        // The jackal keeps running and gains ground while you recover.
        invulnTimer = invulnerableTime;
        Play(hitClip);
        var director = DifficultyDirector.Instance;
        director.OnPlayerHit();
        director.Stumble();

        if (Chaser.Instance != null) Chaser.Instance.OnPlayerStumble();
    }

    void UpdateAnimator()
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;

        // Legs slow down and stop with the world during a stumble.
        var director = DifficultyDirector.Instance;
        if (director != null && director.CurrentSpeed > 0f)
            anim.speed = Mathf.Clamp01(Mathf.Abs(director.WorldSpeed) / director.CurrentSpeed);

        anim.SetBool(GroundedHash, IsGrounded);
        anim.SetBool(DuckingHash, IsDucking);
        anim.SetFloat(VerticalSpeedHash, rb.linearVelocity.y);
    }

    void Play(AudioClip clip)
    {
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
