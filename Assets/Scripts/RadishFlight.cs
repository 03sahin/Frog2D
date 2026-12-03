using UnityEngine;

// RadishFlight: Turpun uçan davranışı.
// - Uçarken: yerçekimsiz, sağa sola süzülür (başlangıç noktası etrafında) ve aşağı yukarı salınır
// - İlk ezmede (Enemy'nin Hurt olayı): yapraklar kopar, yerçekimi açılır, yürüme davranışı (EnemyPatrol) devreye girer
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(EnemyPatrol))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class RadishFlight : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Uçuş")]
    [SerializeField] private float flySpeed = 1.5f;          // Yatay süzülme hızı
    [SerializeField] private float flyRange = 3f;            // Başlangıç noktasından sağa/sola en fazla kaç birim gidecek
    [SerializeField] private bool startMovingRight = false;
    [SerializeField] private float bobAmplitude = 0.3f;      // Aşağı yukarı salınımın yüksekliği
    [SerializeField] private float bobFrequency = 3f;        // Salınımın hızı

    [Header("Algılama")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float wallCheckDistance = 0.2f;

    [Header("Yapraklar Kopunca")]
    [SerializeField] private float groundGravity = 3f;       // Yere düşerken kullanılacak yerçekimi
    [SerializeField] private float landingPause = 0.5f;      // Düştükten sonra koşmaya başlamadan önceki bekleme
    [SerializeField] private ParticleSystem leafBurst;       // Kopan yaprak efekti (çocuk obje)

    [Header("Görsel")]
    [SerializeField] private bool spriteFacesLeft = true;

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Enemy enemy;
    private EnemyPatrol patrol;
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private SpriteRenderer spriteRenderer;

    private Vector2 startPosition;   // Uçuşun merkez noktası
    private float direction;

    // ─────────────────────────────────────────────────────────────
    // Awake(): Bileşenleri bul, uçuş moduna geç
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        patrol = GetComponent<EnemyPatrol>();
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        startPosition = transform.position;
        direction = startMovingRight ? 1f : -1f;

        rb.gravityScale = 0f;     // Uçarken yerçekimi yok
        patrol.enabled = false;   // Yürüme davranışı şimdilik kapalı

        UpdateFacing();
    }

    // Hurt olayına abone ol / aboneliği bırak
    private void OnEnable()
    {
        enemy.Hurt += OnHurt;
    }

    private void OnDisable()
    {
        enemy.Hurt -= OnHurt;
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Uçuş hareketi
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        // Merkezden ne kadar uzaklaştı?
        float offsetX = rb.position.x - startPosition.x;

        // Menzilin sonuna geldiyse veya önünde duvar varsa yön değiştir
        bool reachedRightEnd = direction > 0f && offsetX >= flyRange;
        bool reachedLeftEnd = direction < 0f && offsetX <= -flyRange;

        if (reachedRightEnd || reachedLeftEnd || WallAhead())
        {
            direction *= -1f;
            UpdateFacing();
        }

        // Aşağı yukarı salınım: hedef yükseklik sinüs dalgasıyla değişir
        float targetY = startPosition.y + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;

        // Hedef yüksekliğe yumuşakça yaklaş (aradaki fark ne kadar büyükse o kadar hızlı)
        float verticalSpeed = (targetY - rb.position.y) * 8f;

        rb.linearVelocity = new Vector2(direction * flySpeed, verticalSpeed);
    }

    // ─────────────────────────────────────────────────────────────
    // OnHurt(): İlk ezme. Yapraklar kopar, yürüme moduna geçilir.
    // ─────────────────────────────────────────────────────────────
    private void OnHurt(int hitsRemaining)
    {
        // Yerçekimini aç ve hızı sıfırla: turp aşağı düşsün
        rb.gravityScale = groundGravity;
        rb.linearVelocity = Vector2.zero;

        // Yaprak patlaması
        if (leafBurst != null) leafBurst.Play();

        // Yürüme davranışını aç: uçtuğu yönde yürümeye başlasın, önce kısa bir süre dursun
        patrol.enabled = true;
        patrol.SetDirection(direction);
        patrol.PauseFor(landingPause);

        // Uçuş davranışını kapat (bu script artık işini bitirdi)
        enabled = false;
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────
    private bool WallAhead()
    {
        Bounds b = boxCollider.bounds;
        float frontX = direction > 0f ? b.max.x : b.min.x;
        return Physics2D.Raycast(new Vector2(frontX, b.center.y), Vector2.right * direction, wallCheckDistance, groundLayer);
    }

    private void UpdateFacing()
    {
        if (spriteRenderer == null) return;
        bool movingRight = direction > 0f;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde uçuş menzilini çiz (yeşil çizgi)
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? (Vector3)startPosition : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(center + Vector3.left * flyRange, center + Vector3.right * flyRange);
    }
}