using UnityEngine;

// CrusherBlock: Belirlenen yön sırasıyla hareket eden, duvara çarpınca duran ağır blok (Rock Head / Spike Head).
// - Her yönde hızlanarak ilerler, bir yüzeye çarpınca durur, o yöne uygun Hit animasyonu oynar, bekler, sıradaki yöne geçer
// - Hareket ederken ön yüzü karaktere çarparsa karakter ölür
// - Üstündeki karakteri taşır; karakteri tavana sıkıştırırsa karakter ezilir
// - Arada bir göz kırpar
[RequireComponent(typeof(Rigidbody2D))]
public class CrusherBlock : MonoBehaviour
{
    public enum Direction { Up, Down, Left, Right }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Hareket")]
    [SerializeField] private Direction[] sequence = { Direction.Right, Direction.Left }; // Gidilecek yönlerin sırası (döngü)
    [SerializeField] private float maxSpeed = 12f;        // Ulaşabileceği en yüksek hız
    [SerializeField] private float acceleration = 25f;    // Hızlanma
    [SerializeField] private float pauseAfterHit = 1f;    // Çarptıktan sonra bekleme
    [SerializeField] private float startDelay = 1f;       // Oyun başında ilk hareketten önce bekleme

    [Header("Algılama")]
    [SerializeField] private LayerMask groundLayer;       // Çarpıp duracağı yüzeyler
    [SerializeField] private LayerMask playerLayer;       // Ön yüzüyle ezeceği karakter
    [SerializeField] private float skinWidth = 0.02f;     // Yüzeye tam yapışmasın diye bırakılan küçük boşluk
    [SerializeField] private float topTolerance = 0.15f;  // "Üstünde duruyor" toleransı
    [SerializeField] private float minCrushSpeed = 2f;    // Ön yüzün öldürmesi için gereken en düşük hız

    [Header("Çarpma Efekti")]
    [SerializeField] private float impactShake = 0.3f;

    [Header("Göz Kırpma")]
    [SerializeField] private Vector2 blinkInterval = new Vector2(2f, 5f); // İki göz kırpma arası rastgele süre (min, max)

    private static readonly int BlinkHash = Animator.StringToHash("Blink");
    private static readonly int HitTopHash = Animator.StringToHash("HitTop");
    private static readonly int HitBottomHash = Animator.StringToHash("HitBottom");
    private static readonly int HitLeftHash = Animator.StringToHash("HitLeft");
    private static readonly int HitRightHash = Animator.StringToHash("HitRight");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private Collider2D blockCollider;
    private Animator animator;

    private int sequenceIndex;
    private float currentSpeed;
    private float pauseTimer;
    private float blinkTimer;
    private Rigidbody2D rider;                         // Üstünde duran karakter

    private ContactFilter2D groundFilter;              // Cast için "sadece zemin katmanı" filtresi
    private ContactFilter2D playerFilter;              // Cast için "sadece karakter katmanı" filtresi
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8]; // Cast sonuçlarının yazılacağı hazır dizi

    // ─────────────────────────────────────────────────────────────
    // Awake()
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        blockCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // ContactFilter2D: Cast'in hangi katmanları ve trigger'ları dikkate alacağını belirler
        groundFilter = new ContactFilter2D();
        groundFilter.SetLayerMask(groundLayer);
        groundFilter.useTriggers = false;          // Trigger'lara çarpmasın (tuzak alanları vb.)

        playerFilter = new ContactFilter2D();
        playerFilter.SetLayerMask(playerLayer);
        playerFilter.useTriggers = false;

        pauseTimer = startDelay;
        ResetBlinkTimer();
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Göz kırpma
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        blinkTimer -= Time.deltaTime;
        if (blinkTimer <= 0f)
        {
            if (animator != null) animator.SetTrigger(BlinkHash);
            ResetBlinkTimer();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Hareket, çarpma, ezme ve taşıma
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        if (sequence == null || sequence.Length == 0) return;

        // Bekleme
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.fixedDeltaTime;
            return;
        }

        Direction currentDirection = sequence[sequenceIndex];
        Vector2 direction = ToVector(currentDirection);

        // Hızlan
        currentSpeed = Mathf.MoveTowards(currentSpeed, maxSpeed, acceleration * Time.fixedDeltaTime);
        float step = currentSpeed * Time.fixedDeltaTime;

        // ── 1) ÖN YÜZDE KARAKTER VAR MI? (ezme) ──
        if (currentSpeed >= minCrushSpeed)
        {
            int playerHits = rb.Cast(direction, playerFilter, hits, step + skinWidth);
            for (int i = 0; i < playerHits; i++)
            {
                // Üstünde taşıdığımız karakteri yukarı giderken "ön yüzle ezme" sayma
                if (hits[i].rigidbody == rider) continue;
                KillPlayer(hits[i].collider);
            }
        }

        // ── 2) YOLDA ENGEL VAR MI? ──
        int groundHits = rb.Cast(direction, groundFilter, hits, step + skinWidth);

        float allowedDistance = step;
        bool impact = false;

        for (int i = 0; i < groundHits; i++)
        {
            float distance = hits[i].distance - skinWidth;
            if (distance < allowedDistance)
            {
                allowedDistance = Mathf.Max(0f, distance);
                impact = true;
            }
        }

        // ── 3) HAREKET ET VE ÜSTTEKİ KARAKTERİ TAŞI ──
        Vector2 movement = direction * allowedDistance;
        rb.MovePosition(rb.position + movement);

        if (rider != null && rider.simulated)
        {
            rider.position += movement;
        }

        // ── 4) ÇARPMA ──
        if (impact)
        {
            OnImpact(currentDirection);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // OnImpact(): Bir yüzeye çarptı
    // ─────────────────────────────────────────────────────────────
    private void OnImpact(Direction hitDirection)
    {
        // Yukarı giderken tavana çarptıysa ve üstünde karakter varsa → karakter ezildi!
        if (hitDirection == Direction.Up && rider != null)
        {
            KillPlayer(rider.GetComponent<Collider2D>());
        }

        if (animator != null) animator.SetTrigger(HitTriggerFor(hitDirection));

        if (IsOnScreen())
        {
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(impactShake);
            SFX.Play(SoundType.BoxBreak);
        }

        currentSpeed = 0f;
        pauseTimer = pauseAfterHit;
        sequenceIndex = (sequenceIndex + 1) % sequence.Length; // Sıradaki yön
    }

    // ─────────────────────────────────────────────────────────────
    // Üstünde duran karakteri takip et
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;

        bool onTop = collision.collider.bounds.min.y >= blockCollider.bounds.max.y - topTolerance;
        if (onTop) rider = collision.rigidbody;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody == rider) rider = null;
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────
    private void KillPlayer(Collider2D playerCollider)
    {
        if (playerCollider == null) return;

        PlayerHealth health = playerCollider.GetComponent<PlayerHealth>();
        if (health != null && !health.IsDead)
        {
            health.Die();
        }
    }

    private static Vector2 ToVector(Direction direction)
    {
        switch (direction)
        {
            case Direction.Up:    return Vector2.up;
            case Direction.Down:  return Vector2.down;
            case Direction.Left:  return Vector2.left;
            default:              return Vector2.right;
        }
    }

    // Hangi yöne giderken çarptıysa o taraftaki Hit animasyonu (sağa giderken sağ yüzü çarpar)
    private static int HitTriggerFor(Direction direction)
    {
        switch (direction)
        {
            case Direction.Up:    return HitTopHash;
            case Direction.Down:  return HitBottomHash;
            case Direction.Left:  return HitLeftHash;
            default:              return HitRightHash;
        }
    }

    private void ResetBlinkTimer()
    {
        blinkTimer = Random.Range(blinkInterval.x, blinkInterval.y);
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
}