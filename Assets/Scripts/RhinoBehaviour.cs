using UnityEngine;

// RhinoBehaviour: Karakteri görünce hücum eden gergedan.
// Bekliyor (etrafı kollar) → Hazırlanıyor → Hücum (yavaştan hızlıya ivmelenir) → (duvar) Sersemledi → döner → Bekliyor
//                                                                              → (uçurum) fren → Bekliyor
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class RhinoBehaviour : MonoBehaviour
{
    private enum RhinoState
    {
        Idle,
        Windup,
        Charging,
        Stunned
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Bekleme")]
    [SerializeField] private float lookInterval = 2.5f;

    [Header("Algılama")]
    [SerializeField] private float detectRange = 8f;
    [SerializeField] private float detectHeight = 1.2f;

    [Header("Hücum")]
    [SerializeField] private float windupTime = 0.35f;
    [SerializeField] private float chargeStartSpeed = 2f;      // YENİ: Hücumun başlangıç hızı
    [SerializeField] private float chargeSpeed = 10f;          // Ulaşabileceği en yüksek hız
    [SerializeField] private float chargeAcceleration = 12f;   // YENİ: Saniyede ne kadar hızlanır (2'den 10'a yaklaşık 0.7 sn)

    [Header("Sersemleme")]
    [SerializeField] private float stunDuration = 1.2f;
    [SerializeField] private float stunShake = 0.4f;           // Tam hızla çarpınca sarsıntı (yavaş çarpınca daha az)

    [Header("Algılama Işınları")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float wallCheckDistance = 0.15f;
    [SerializeField] private float ledgeCheckDistance = 0.6f;

    [Header("Görsel")]
    [SerializeField] private bool spriteFacesLeft = true;

    private static readonly int StateHash = Animator.StringToHash("State");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    private Transform player;
    private PlayerHealth playerHealth;

    private RhinoState state = RhinoState.Idle;
    private float direction;
    private float timer;
    private float currentChargeSpeed;   // YENİ: Hücum sırasında o anki hız

    // ─────────────────────────────────────────────────────────────
    // Awake / Start
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        direction = spriteFacesLeft ? -1f : 1f;
        UpdateFacing();
    }

    private void Start()
    {
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null) player = playerHealth.transform;

        timer = lookInterval;
        SetAnimState(0);
    }

    // YENİ: Script kapanınca (ölümde) animasyon hızını normale döndür, Hit animasyonu doğru hızda oynasın
    private void OnDisable()
    {
        if (animator != null) animator.speed = 1f;
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Durum makinesi
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        switch (state)
        {
            // ── BEKLİYOR ──
            case RhinoState.Idle:
                StopHorizontal();

                timer -= Time.fixedDeltaTime;
                if (timer <= 0f)
                {
                    Turn();
                    timer = lookInterval;
                }

                if (PlayerInSight())
                {
                    state = RhinoState.Windup;
                    timer = windupTime;
                }
                break;

            // ── HAZIRLANIYOR ──
            case RhinoState.Windup:
                StopHorizontal();
                timer -= Time.fixedDeltaTime;

                if (timer <= 0f)
                {
                    state = RhinoState.Charging;
                    currentChargeSpeed = chargeStartSpeed; // YENİ: Yavaş başla
                    SetAnimState(1);
                }
                break;

            // ── HÜCUM ──
            case RhinoState.Charging:
                if (WallAhead())
                {
                    // YENİ: Çarpma hızının azami hıza oranı (0 ile 1 arası). Sarsıntı buna göre ölçeklenir.
                    float impactRatio = currentChargeSpeed / chargeSpeed;

                    StopHorizontal();
                    state = RhinoState.Stunned;
                    timer = stunDuration;
                    SetAnimState(2);
                    SetAnimSpeed(1f); // YENİ: HitWall animasyonu normal hızda

                    if (IsOnScreen())
                    {
                        if (CameraShake.Instance != null) CameraShake.Instance.Shake(stunShake * impactRatio);
                        SFX.Play(SoundType.BoxBreak);
                    }
                }
                else if (IsGrounded() && !GroundAhead())
                {
                    StopHorizontal();
                    state = RhinoState.Idle;
                    timer = lookInterval;
                    SetAnimState(0);
                    SetAnimSpeed(1f); // YENİ
                }
                else
                {
                    // YENİ: Hızı her fizik adımında azami hıza doğru kademeli artır.
                    // MoveTowards(şu anki, hedef, en fazla değişim) → hedefi asla aşmaz.
                    currentChargeSpeed = Mathf.MoveTowards(currentChargeSpeed, chargeSpeed, chargeAcceleration * Time.fixedDeltaTime);
                    rb.linearVelocity = new Vector2(direction * currentChargeSpeed, rb.linearVelocity.y);

                    // YENİ: Bacaklar hızla orantılı hareket etsin (yavaşken 0.5x, tam hızda 1.5x)
                    float speedRatio = currentChargeSpeed / chargeSpeed;
                    SetAnimSpeed(Mathf.Lerp(0.5f, 1.5f, speedRatio));
                }
                break;

            // ── SERSEMLEDİ ──
            case RhinoState.Stunned:
                StopHorizontal();
                timer -= Time.fixedDeltaTime;

                if (timer <= 0f)
                {
                    Turn();
                    state = RhinoState.Idle;
                    timer = lookInterval;
                    SetAnimState(0);
                }
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // ALGILAMA
    // ─────────────────────────────────────────────────────────────
    private bool PlayerInSight()
    {
        if (player == null) return false;
        if (playerHealth != null && playerHealth.IsDead) return false;

        Vector2 toPlayer = player.position - transform.position;

        float along = toPlayer.x * direction;
        if (along <= 0f || along > detectRange) return false;
        if (Mathf.Abs(toPlayer.y) > detectHeight) return false;

        RaycastHit2D hit = Physics2D.Raycast(transform.position, toPlayer.normalized, toPlayer.magnitude, groundLayer);
        return hit.collider == null;
    }

    private bool IsGrounded()
    {
        Bounds b = boxCollider.bounds;
        return Physics2D.Raycast(b.center, Vector2.down, b.extents.y + 0.1f, groundLayer);
    }

    private bool WallAhead()
    {
        Bounds b = boxCollider.bounds;
        float frontX = direction > 0f ? b.max.x : b.min.x;
        return Physics2D.Raycast(new Vector2(frontX, b.center.y), Vector2.right * direction, wallCheckDistance, groundLayer);
    }

    private bool GroundAhead()
    {
        Bounds b = boxCollider.bounds;
        float frontX = direction > 0f ? b.max.x : b.min.x;
        return Physics2D.Raycast(new Vector2(frontX + direction * 0.05f, b.min.y), Vector2.down, ledgeCheckDistance, groundLayer);
    }

    private bool IsOnScreen()
    {
        Camera cam = Camera.main;
        if (cam == null) return true;

        Vector3 viewport = cam.WorldToViewportPoint(transform.position);
        const float margin = 0.05f;
        return viewport.x > -margin && viewport.x < 1f + margin
            && viewport.y > -margin && viewport.y < 1f + margin;
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────
    private void StopHorizontal()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private void Turn()
    {
        direction *= -1f;
        UpdateFacing();
    }

    private void UpdateFacing()
    {
        if (spriteRenderer == null) return;
        bool facingRight = direction > 0f;
        spriteRenderer.flipX = spriteFacesLeft ? facingRight : !facingRight;
    }

    private void SetAnimState(int value)
    {
        if (animator != null) animator.SetInteger(StateHash, value);
    }

    // YENİ: Animator'ın oynatma hızını ayarlar (1 = normal)
    private void SetAnimSpeed(float value)
    {
        if (animator != null) animator.speed = value;
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde görüş alanını çiz
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        float dir = Application.isPlaying ? direction : (spriteFacesLeft ? -1f : 1f);
        Vector3 center = transform.position + Vector3.right * dir * detectRange / 2f;

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireCube(center, new Vector3(detectRange, detectHeight * 2f, 0f));
    }
}