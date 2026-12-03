using UnityEngine;              // Unity'nin temel özellikleri
using UnityEngine.InputSystem;  // Yeni Input System

// PlayerMovement: Karakterin tüm hareketleri.
// Koşma (hızlanmalı), zıplama, çift zıplama, duvarda kayma, duvardan zıplama, coyote time, jump buffer,
// dışarıdan sektirme (Bounce), zemin yüzeyleri (buz, çamur, kum),
// hızlı düşüş ve tuşu erken bırakınca kısa zıplama.
public class PlayerMovement : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR (Inspector'da görünür)
    // ─────────────────────────────────────────────────────────────

    [Header("Hareket Ayarları")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float groundAcceleration = 200f;
    [SerializeField] private float airAcceleration = 200f;

    [Header("Zıplama Ayarları")]
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private float doubleJumpForce = 12f;
    [SerializeField] private int maxAirJumps = 1;

    [Header("Yerçekimi Hissi")]                                   // YENİ
    [SerializeField] private float fallGravityMultiplier = 1.8f;  // YENİ: Düşerken yerçekimi kaç kat (1 = eskisi gibi)
    [SerializeField] private float jumpRiseMultiplier = 1.6f;     // Zıplarken yükseliş hızı (1 = eski his). Yükseklik değişmez, sadece hızlanır
    [SerializeField] private float maxFallSpeed = 22f;            // YENİ: En yüksek düşme hızı

    [Header("Zıplama Hissi")]
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;

    [Header("Zemin Algılama")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask surfaceLayer;

    [Header("Duvar Ayarları")]
    [SerializeField] private Transform wallCheck;
    [SerializeField] private Vector2 wallCheckSize = new Vector2(0.2f, 1.4f);
    [SerializeField] private float wallSlideSpeed = 2f;
    [SerializeField] private Vector2 wallJumpForce = new Vector2(10f, 14f);
    [SerializeField] private float wallJumpLockTime = 0.2f;

    // ─────────────────────────────────────────────────────────────
    // ANIMATOR PARAMETRE NUMARALARI
    // ─────────────────────────────────────────────────────────────
    private static readonly int SpeedHash         = Animator.StringToHash("Speed");
    private static readonly int YVelocityHash     = Animator.StringToHash("yVelocity");
    private static readonly int IsGroundedHash    = Animator.StringToHash("isGrounded");
    private static readonly int IsWallSlidingHash = Animator.StringToHash("isWallSliding");
    private static readonly int DoubleJumpHash    = Animator.StringToHash("DoubleJump");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private Animator animator;
    private InputAction moveAction;
    private InputAction jumpAction;

    private float horizontalInput;
    private bool jumpHeld;              // YENİ: Zıplama tuşu basılı mı?
    private bool isGrounded;
    private bool isFacingRight = true;
    private int airJumpsLeft;

    private bool isTouchingWall;
    private bool isWallSliding;
    private float wallJumpLockTimer;

    private float coyoteTimer;
    private float jumpBufferTimer;

    private GroundSurface currentSurface;

    private float baseGravity;          // YENİ: Rigidbody'nin Inspector'daki yerçekimi (3)
    private bool isPlayerJumpRising;    // YENİ: Şu anki yükseliş oyuncunun kendi zıplaması mı? (kısa zıplama sadece bunda)

    // ─────────────────────────────────────────────────────────────
    // DIŞARIYA AÇIK BİLGİLER
    // ─────────────────────────────────────────────────────────────
    public bool IsGrounded => isGrounded && rb.linearVelocity.y <= 0.01f;
    public GroundSurface CurrentSurface => currentSurface;

    // ─────────────────────────────────────────────────────────────
    // Awake()
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        moveAction = InputSystem.actions.FindAction("Player/Move");
        jumpAction = InputSystem.actions.FindAction("Player/Jump");

        if (moveAction == null || jumpAction == null)
        {
            Debug.LogError("PlayerMovement: 'Player/Move' veya 'Player/Jump' bulunamadı! " +
                           "Project Settings > Input System Package > Project-wide Actions ayarını kontrol et.");
        }

        airJumpsLeft = maxAirJumps;
        baseGravity = rb.gravityScale; // YENİ

        ValidateAnimatorParameters();
    }

    // YENİ: Script kapanınca (ölüm, pause) yerçekimini normale döndür
    private void OnDisable()
    {
        if (rb != null && baseGravity > 0f) rb.gravityScale = baseGravity;
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Girişleri oku
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        if (moveAction == null || jumpAction == null) return;

        horizontalInput = moveAction.ReadValue<Vector2>().x;
        jumpHeld = jumpAction.IsPressed(); // YENİ

        if (jumpAction.WasPressedThisFrame())
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer -= Time.deltaTime;
        }

        if (wallJumpLockTimer <= 0f)
        {
            FlipIfNeeded();
        }

        UpdateAnimator();
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Fizik
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        // 1) SENSÖRLER
        Collider2D groundCollider = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        isGrounded = groundCollider != null;
        isTouchingWall = Physics2D.OverlapBox(wallCheck.position, wallCheckSize, 0f, groundLayer);

        if (isGrounded)
        {
            currentSurface = groundCollider.GetComponent<GroundSurface>();

            if (currentSurface == null)
            {
                Collider2D surfaceCollider = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, surfaceLayer);
                currentSurface = surfaceCollider != null ? surfaceCollider.GetComponent<GroundSurface>() : null;
            }
        }

        // 2) DUVARDA KAYMA DURUMU
        float facingSign = isFacingRight ? 1f : -1f;
        bool pushingIntoWall = horizontalInput * facingSign > 0f;
        isWallSliding = isTouchingWall && !isGrounded && pushingIntoWall && rb.linearVelocity.y < 0f;

        // 3) COYOTE SAYACI VE HAVA HAKKI
        bool standingOnGround = isGrounded && rb.linearVelocity.y <= 0.01f;

        if (standingOnGround)
        {
            coyoteTimer = coyoteTime;
            airJumpsLeft = maxAirJumps;
        }
        else
        {
            coyoteTimer -= Time.fixedDeltaTime;
        }

        if (isWallSliding)
        {
            airJumpsLeft = maxAirJumps;
        }

        // 4) YATAY HAREKET
        if (wallJumpLockTimer > 0f)
        {
            wallJumpLockTimer -= Time.fixedDeltaTime;
        }
        else
        {
            bool onSurface = isGrounded && currentSurface != null;
            float speedMultiplier = onSurface ? currentSurface.SpeedMultiplier : 1f;
            float accelerationMultiplier = onSurface ? currentSurface.AccelerationMultiplier : 1f;

            float targetSpeed = horizontalInput * moveSpeed * speedMultiplier;
            float acceleration = isGrounded ? groundAcceleration * accelerationMultiplier : airAcceleration;

            float newHorizontalSpeed = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, acceleration * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(newHorizontalSpeed, rb.linearVelocity.y);
        }

        // 5) DUVARDA KAYMA HIZ SINIRI
        if (isWallSliding)
        {
            float limitedFallSpeed = Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, limitedFallSpeed);
        }

        // 6) ZIPLAMA
        if (jumpBufferTimer > 0f)
        {
            bool didJump = false;

            if (coyoteTimer > 0f)
            {
                float jumpMultiplier = currentSurface != null ? currentSurface.JumpMultiplier : 1f;
                Jump(jumpForce * jumpMultiplier);
                SFX.Play(SoundType.Jump);
                didJump = true;
            }
            else if (isTouchingWall)
            {
                WallJump();
                SFX.Play(SoundType.WallJump);
                didJump = true;
            }
            else if (airJumpsLeft > 0)
            {
                Jump(doubleJumpForce);
                airJumpsLeft--;
                didJump = true;
                animator.SetTrigger(DoubleJumpHash);
                SFX.Play(SoundType.DoubleJump);
            }

            if (didJump)
            {
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
            }
        }

        // 7) YENİ: YERÇEKİMİ HİSSİ
        ApplyGravityFeel();
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: ApplyGravityFeel(): Düşerken güçlü yerçekimi, tuş bırakılınca kısa zıplama, düşme hızı sınırı
    // ─────────────────────────────────────────────────────────────
        private void ApplyGravityFeel()
    {
        float verticalSpeed = rb.linearVelocity.y;

        // Yükseliş bittiyse "oyuncunun zıplaması" bayrağını kapat
        if (verticalSpeed <= 0f) isPlayerJumpRising = false;

        float multiplier = 1f;

        if (verticalSpeed < 0f && !isWallSliding)
        {
            // Düşüş: daha güçlü yerçekimi
            multiplier = fallGravityMultiplier;
        }
        else if (verticalSpeed > 0f && isPlayerJumpRising)
        {
            // Oyuncunun kendi zıplaması: hızlı yükseliş (tuşa ne kadar basıldığı önemsiz)
            multiplier = jumpRiseMultiplier;
        }

        rb.gravityScale = baseGravity * multiplier;

        // Düşme hızını sınırla
        if (rb.linearVelocity.y < -maxFallSpeed)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Bounce(): Karakteri dışarıdan yukarı sektirir (düşman, trambolin, ok...)
    // ─────────────────────────────────────────────────────────────
    public void Bounce(float force)
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);
        airJumpsLeft = maxAirJumps;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        isPlayerJumpRising = false; // YENİ: Sekmeler tuşa bağlı değil, her zaman tam yükseklik
    }

    // ─────────────────────────────────────────────────────────────
    // UpdateAnimator()
    // ─────────────────────────────────────────────────────────────
    private void UpdateAnimator()
    {
        animator.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
        animator.SetFloat(YVelocityHash, rb.linearVelocity.y);
        animator.SetBool(IsGroundedHash, isGrounded);
        animator.SetBool(IsWallSlidingHash, isWallSliding);
    }

    // ─────────────────────────────────────────────────────────────
    // ValidateAnimatorParameters()
    // ─────────────────────────────────────────────────────────────
    private void ValidateAnimatorParameters()
    {
        if (animator == null)
        {
            Debug.LogError("PlayerMovement: Player üzerinde Animator bileşeni bulunamadı!");
            return;
        }

        string[] requiredParameters = { "Speed", "yVelocity", "isGrounded", "isWallSliding", "isDead", "DoubleJump" };

        foreach (string requiredName in requiredParameters)
        {
            bool found = false;

            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == requiredName)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                Debug.LogError($"Animator parametresi bulunamadı: '{requiredName}'. " +
                               "Animator > Parameters listesinde bu ismin birebir (büyük-küçük harf dahil) olduğunu kontrol et.");
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────
    private void Jump(float force)
    {
        // Yükselişte yerçekimi arttığı için hızı da kökü oranında artır: yükseklik aynı kalır, zıplama hızlanır
        float scaledForce = force * Mathf.Sqrt(jumpRiseMultiplier);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, scaledForce);
        isPlayerJumpRising = true;
    }

    private void WallJump()
    {
        float awayDirection = isFacingRight ? -1f : 1f;
        float scaledUp = wallJumpForce.y * Mathf.Sqrt(jumpRiseMultiplier);
        rb.linearVelocity = new Vector2(awayDirection * wallJumpForce.x, scaledUp);
        Flip();
        wallJumpLockTimer = wallJumpLockTime;
        isWallSliding = false;
        isPlayerJumpRising = true;
    }

    private void FlipIfNeeded()
    {
        if ((isFacingRight && horizontalInput < 0f) || (!isFacingRight && horizontalInput > 0f))
        {
            Flip();
        }
    }

    private void Flip()
    {
        isFacingRight = !isFacingRight;

        Vector3 scale = transform.localScale;
        scale.x *= -1f;
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        if (wallCheck != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(wallCheck.position, wallCheckSize);
        }
    }
}