using UnityEngine;

// FatBirdBehaviour: Havada süzülen, karakter altına gelince yere çakılan, sonra yavaşça geri yükselen kuş.
// Durumlar: Süzülüyor → Düşüyor → Yerde → Yükseliyor → Süzülüyor
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class FatBirdBehaviour : MonoBehaviour
{
    private enum BirdState
    {
        Hovering,   // Havada süzülüyor
        Falling,    // Aşağı çakılıyor
        Grounded,   // Yerde sersemlemiş
        Rising      // Evine geri yükseliyor
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Tetiklenme")]
    [SerializeField] private float triggerWidth = 1.2f;   // Karakter kuşun en fazla bu kadar sağında/solundaysa "altında" sayılır
    [SerializeField] private float triggerDepth = 10f;    // Karakter kuşun en fazla bu kadar aşağısındaysa tetiklenir

    [Header("Düşüş")]
    [SerializeField] private float fallSpeed = 14f;       // Çakılma hızı
    [SerializeField] private float maxFallDistance = 15f; // Altında zemin yoksa (çukur) en fazla bu kadar düşüp geri döner
    [SerializeField] private float impactShake = 0.4f;    // Yere çarpınca ekran sarsıntısı gücü

    [Header("Yerde ve Yükselme")]
    [SerializeField] private float groundWait = 1.2f;     // Yerde sersem bekleme süresi
    [SerializeField] private float riseSpeed = 2f;        // Yükselme hızı (yavaş)

    [Header("Süzülme")]
    [SerializeField] private float bobAmplitude = 0.15f;
    [SerializeField] private float bobFrequency = 3f;

    [Header("Algılama")]
    [SerializeField] private LayerMask groundLayer;

    private static readonly int IsFallingHash = Animator.StringToHash("isFalling");
    private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private Animator animator;

    private Transform player;
    private PlayerHealth playerHealth;

    private Vector2 homePosition;
    private BirdState state = BirdState.Hovering;
    private float groundTimer;

    // ─────────────────────────────────────────────────────────────
    // Awake / Start
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        animator = GetComponent<Animator>();

        homePosition = transform.position;
        rb.gravityScale = 0f; // Hareketi tamamen kod yönetiyor
    }

    private void Start()
    {
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null) player = playerHealth.transform;
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Durum makinesi
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        switch (state)
        {
            // ── SÜZÜLÜYOR ──
            case BirdState.Hovering:
            {
                // Evinin etrafında hafifçe aşağı yukarı salın, yatayda evinde kal
                float targetY = homePosition.y + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
                float verticalSpeed = (targetY - rb.position.y) * 8f;
                float horizontalSpeed = (homePosition.x - rb.position.x) * 8f;
                rb.linearVelocity = new Vector2(horizontalSpeed, verticalSpeed);

                if (PlayerIsBelow())
                {
                    state = BirdState.Falling;
                    SetAnimation(falling: true, grounded: false);
                }
                break;
            }

            // ── DÜŞÜYOR ──
            case BirdState.Falling:
            {
                rb.linearVelocity = new Vector2(0f, -fallSpeed);

                if (IsGrounded())
                {
                    // Yere çarptı
                    rb.linearVelocity = Vector2.zero;
                    groundTimer = groundWait;
                    state = BirdState.Grounded;
                    SetAnimation(falling: false, grounded: true);

                    if (IsOnScreen())
                    {
                        if (CameraShake.Instance != null) CameraShake.Instance.Shake(impactShake);
                        SFX.Play(SoundType.Land);
                    }
                }
                else if (homePosition.y - rb.position.y > maxFallDistance)
                {
                    // Altında zemin yok (çukur): fazla düşmeden geri dön
                    state = BirdState.Rising;
                    SetAnimation(falling: false, grounded: false);
                }
                break;
            }

            // ── YERDE ──
            case BirdState.Grounded:
            {
                rb.linearVelocity = Vector2.zero;
                groundTimer -= Time.fixedDeltaTime;

                if (groundTimer <= 0f)
                {
                    state = BirdState.Rising;
                    SetAnimation(falling: false, grounded: false); // Kanat çırpma animasyonuna dön
                }
                break;
            }

            // ── YÜKSELİYOR ──
            case BirdState.Rising:
            {
                rb.linearVelocity = new Vector2(0f, riseSpeed);

                if (rb.position.y >= homePosition.y)
                {
                    rb.position = new Vector2(rb.position.x, homePosition.y);
                    state = BirdState.Hovering;
                }
                break;
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────

    // Karakter yaşıyor ve tam altında mı?
    private bool PlayerIsBelow()
    {
        if (player == null) return false;
        if (playerHealth != null && playerHealth.IsDead) return false;

        float horizontalDistance = Mathf.Abs(player.position.x - rb.position.x);
        float verticalDistance = rb.position.y - player.position.y; // Pozitifse karakter aşağıda

        return horizontalDistance <= triggerWidth
            && verticalDistance > 0f
            && verticalDistance <= triggerDepth;
    }

    // Alt kenarın hemen altında zemin var mı?
    private bool IsGrounded()
    {
        Bounds b = boxCollider.bounds;
        Vector2 origin = new Vector2(b.center.x, b.min.y);
        return Physics2D.Raycast(origin, Vector2.down, 0.1f, groundLayer);
    }

    private void SetAnimation(bool falling, bool grounded)
    {
        if (animator == null) return;
        animator.SetBool(IsFallingHash, falling);
        animator.SetBool(IsGroundedHash, grounded);
    }

    // Oyun kamerasının görüş alanında mı? (Ekran dışındaki çarpmalar sarsmasın)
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
    // Editörde tetiklenme alanını çiz (sarı dikdörtgen)
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        Vector3 top = Application.isPlaying ? (Vector3)homePosition : transform.position;
        Vector3 center = top + Vector3.down * (triggerDepth / 2f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, new Vector3(triggerWidth * 2f, triggerDepth, 0f));
    }
}