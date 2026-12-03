using UnityEngine;

// SkullBoss: Odada çapraz uçup her yüzeyden seken mini-boss kafatası.
// - SAKİN: tepesine basılabilir (StompZone açık)
// - Ezilince ÖFKELİ: sersemler, hızlanır, her tarafı yanar (FireHitbox açık, tepesine basan ölür)
// - Belirli süre sonra SAKİNLEŞİR. Her öfke bir öncekinden uzun sürer. Kazanılan hız kalıcıdır.
// - Duvarlara, zemine ve tavana çarpınca kendiliğinden seker. Görünmez sınır (arena) isteğe bağlıdır.
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(Rigidbody2D))]
public class SkullBoss : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Hareket")]
    [SerializeField] private float startSpeed = 3f;
    [SerializeField] private float speedMultiplierPerHit = 1.35f; // Her ezmede hız bu oranla artar (kalıcı)
    [SerializeField] private Vector2 startDirection = new Vector2(1f, 1f);

    [Header("Arena (isteğe bağlı)")]
    [SerializeField] private bool useArenaBounds = false;              // Kapalıysa sadece gerçek duvarlardan seker (önerilen)
    [SerializeField] private Vector2 arenaSize = new Vector2(16f, 8f); // Açıksa: doğduğu nokta merkezli görünmez sınır

    [Header("Sekme ve Sersemleme")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float bounceShake = 0.15f;
    [SerializeField] private float hurtStunTime = 0.5f;

    [Header("Öfke")]
    [SerializeField] private float firstAngryDuration = 4f;       // İlk öfkenin süresi
    [SerializeField] private float angryDurationIncrease = 3f;    // Her yeni öfkede süreye eklenecek miktar
    [SerializeField] private Collider2D stompZone;                // Ezilme alanı (sakinken açık)
    [SerializeField] private Collider2D fireHitbox;               // Ateş alanı (öfkeliyken açık, Trap etiketli)

    [Header("Alevler")]
    [SerializeField] private ParticleSystem calmFlames;
    [SerializeField] private ParticleSystem angryFlames;

    [Header("Görsel")]
    [SerializeField] private bool spriteFacesLeft = false;

    private static readonly int HitWallHash = Animator.StringToHash("HitWall");
    private static readonly int IsAngryHash = Animator.StringToHash("isAngry");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Enemy enemy;
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private Vector2 arenaCenter;
    private Vector2 direction;
    private float currentSpeed;
    private float stunTimer;

    private bool isAngry;
    private float angryTimer;
    private int angerCount;

    public bool IsAngry => isAngry;

    // ─────────────────────────────────────────────────────────────
    // Awake / OnEnable / OnDisable
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // Hızlanınca duvarın içinden geçmesin
        arenaCenter = transform.position;
        direction = startDirection.normalized;
        currentSpeed = startSpeed;

        SetAngry(false);
        UpdateFacing();
    }

    private void OnEnable()
    {
        enemy.Hurt += OnHurt;
    }

    private void OnDisable()
    {
        enemy.Hurt -= OnHurt;
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Sersemleme, öfke sayacı, (isteğe bağlı) arena sınırı ve uçuş
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        // ── SERSEMLEME ──
        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = Vector2.zero;

            // Sersemlik bittiği an, öfkeliyse ateş alanını aç (karakter sekip uzaklaştı)
            if (stunTimer <= 0f && isAngry && fireHitbox != null)
            {
                fireHitbox.enabled = true;
            }
            return;
        }

        // ── ÖFKE SAYACI ──
        if (isAngry)
        {
            angryTimer -= Time.fixedDeltaTime;
            if (angryTimer <= 0f)
            {
                SetAngry(false); // Sakinleş. Hız aynen korunur.
            }
        }

        // ── ARENA SINIRI (isteğe bağlı yedek: duvarsız açık alanlar için) ──
        if (useArenaBounds)
        {
            Vector2 offset = rb.position - arenaCenter;
            Vector2 halfSize = arenaSize / 2f;

            if (Mathf.Abs(offset.x) > halfSize.x && Mathf.Sign(offset.x) == Mathf.Sign(direction.x))
            {
                direction.x = -direction.x;
                OnBounce();
            }
            if (Mathf.Abs(offset.y) > halfSize.y && Mathf.Sign(offset.y) == Mathf.Sign(direction.y))
            {
                direction.y = -direction.y;
                OnBounce();
            }
        }

        rb.linearVelocity = direction * currentSpeed;
    }

    // ─────────────────────────────────────────────────────────────
    // OnCollisionEnter2D(): Duvar, zemin ve tavandan yansı
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionEnter2D(Collision2D collision)
    {
        bool hitGround = (groundLayer.value & (1 << collision.gameObject.layer)) != 0;
        if (!hitGround) return;

        Vector2 normal = collision.GetContact(0).normal;
        direction = Vector2.Reflect(direction, normal);

        // Tam yatay veya tam dikey bir yöne kilitlenmesin
        if (Mathf.Abs(direction.x) < 0.3f) direction.x = 0.5f * Mathf.Sign(direction.x == 0f ? 1f : direction.x);
        if (Mathf.Abs(direction.y) < 0.3f) direction.y = 0.5f * Mathf.Sign(direction.y == 0f ? 1f : direction.y);
        direction = direction.normalized;

        OnBounce();
    }

    // ─────────────────────────────────────────────────────────────
    // OnHurt(): Ezildi (ölmedi) → sersemle, hızlan, öfkelen
    // ─────────────────────────────────────────────────────────────
    private void OnHurt(int hitsRemaining)
    {
        stunTimer = hurtStunTime;
        currentSpeed *= speedMultiplierPerHit;

        angerCount++;
        angryTimer = firstAngryDuration + (angerCount - 1) * angryDurationIncrease;

        if (animator != null) animator.ResetTrigger(HitWallHash);

        SetAngry(true);

        // Ateş alanını henüz açma (karakter hâlâ tepede). Sersemlik bitince FixedUpdate açacak.
        if (fireHitbox != null) fireHitbox.enabled = false;

        // Yukarı doğru yön al, karakterin üstüne düşmesin
        direction = new Vector2(direction.x, Mathf.Abs(direction.y)).normalized;
    }

    // ─────────────────────────────────────────────────────────────
    // SetAngry(): Sakin ↔ öfkeli geçişi
    // ─────────────────────────────────────────────────────────────
    private void SetAngry(bool angry)
    {
        isAngry = angry;

        if (stompZone != null) stompZone.enabled = !angry;
        if (fireHitbox != null) fireHitbox.enabled = angry;

        if (calmFlames != null)
        {
            if (angry) calmFlames.Stop(); else calmFlames.Play();
        }
        if (angryFlames != null)
        {
            if (angry) angryFlames.Play(); else angryFlames.Stop();
        }

        if (animator != null) animator.SetBool(IsAngryHash, angry);
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────
    private void OnBounce()
    {
        UpdateFacing();
        if (animator != null) animator.SetTrigger(HitWallHash);

        if (IsOnScreen())
        {
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(bounceShake);
            SFX.Play(SoundType.BoxHit);
        }
    }

    private void UpdateFacing()
    {
        if (spriteRenderer == null || Mathf.Abs(direction.x) < 0.01f) return;
        bool movingRight = direction.x > 0f;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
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

    // Editörde arena sınırını çiz (sadece kullanılıyorsa)
    private void OnDrawGizmosSelected()
    {
        if (!useArenaBounds) return;

        Vector3 center = Application.isPlaying ? (Vector3)arenaCenter : transform.position;
        Gizmos.color = new Color(0.7f, 0.2f, 1f);
        Gizmos.DrawWireCube(center, arenaSize);
    }
}