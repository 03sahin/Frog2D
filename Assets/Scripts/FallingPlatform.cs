using UnityEngine;

// FallingPlatform: Üstüne basılınca titreyip düşen, bir süre sonra yerinde yeniden beliren platform.
// Durumlar: Süzülüyor → Titriyor → Düşüyor → Gizli → (yeniden belirir) Süzülüyor
[RequireComponent(typeof(Rigidbody2D))]
public class FallingPlatform : MonoBehaviour
{
    private enum PlatformState
    {
        Idle,     // Süzülüyor, basılmayı bekliyor
        Shaking,  // Titriyor (uyarı)
        Falling,  // Düşüyor
        Hidden    // Gizli, yeniden belirmeyi bekliyor
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Süreler")]
    [SerializeField] private float shakeTime = 0.5f;     // Basıldıktan sonra düşmeden önce titreme süresi
    [SerializeField] private float fallTime = 1.2f;      // Düşmeye başladıktan kaç sn sonra kaybolsun
    [SerializeField] private float respawnTime = 3f;     // Kaybolduktan kaç sn sonra yeniden belirsin

    [Header("Titreme ve Düşüş")]
    [SerializeField] private float shakeAmount = 0.04f;  // Titreme genliği (birim)
    [SerializeField] private float fallGravity = 3f;     // Düşerken yerçekimi (karakterle aynı: birlikte düşsünler)

    [Header("Algılama")]
    [SerializeField] private float topTolerance = 0.15f;

    private static readonly int IsOnHash = Animator.StringToHash("isOn");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private Collider2D platformCollider;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    private Vector2 startPosition;
    private PlatformState state = PlatformState.Idle;
    private float timer;

    // ─────────────────────────────────────────────────────────────
    // Awake()
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        platformCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        startPosition = transform.position;

        rb.bodyType = RigidbodyType2D.Kinematic;   // Süzülürken sabit
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.freezeRotation = true;                  // Düşerken dönmesin

        SetPropeller(true);
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Durum makinesi
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        switch (state)
        {
            case PlatformState.Shaking:
                timer -= Time.fixedDeltaTime;

                // Başlangıç noktasının etrafında rastgele küçük sarsıntı
                // Random.insideUnitCircle: yarıçapı 1 olan dairenin içinde rastgele bir nokta
                rb.MovePosition(startPosition + Random.insideUnitCircle * shakeAmount);

                if (timer <= 0f) StartFalling();
                break;

            case PlatformState.Falling:
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f) Hide();
                break;

            case PlatformState.Hidden:
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f) Respawn();
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // OnCollisionStay2D(): Karakter üstüne bastıysa titremeye başla
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (state != PlatformState.Idle) return;
        if (!collision.collider.CompareTag("Player")) return;

        bool onTop = collision.collider.bounds.min.y >= platformCollider.bounds.max.y - topTolerance;
        if (!onTop) return;

        state = PlatformState.Shaking;
        timer = shakeTime;
    }

    // ─────────────────────────────────────────────────────────────
    // DURUM GEÇİŞLERİ
    // ─────────────────────────────────────────────────────────────
    private void StartFalling()
    {
        state = PlatformState.Falling;
        timer = fallTime;

        rb.position = startPosition;               // Titremeden kalan küçük kaymayı düzelt
        rb.bodyType = RigidbodyType2D.Dynamic;     // Artık yerçekimi etkiler
        rb.gravityScale = fallGravity;
        rb.linearVelocity = Vector2.zero;

        SetPropeller(false);                       // Pervane durdu
    }

    private void Hide()
    {
        state = PlatformState.Hidden;
        timer = respawnTime;

        rb.bodyType = RigidbodyType2D.Kinematic;   // Tekrar sabit
        rb.linearVelocity = Vector2.zero;

        spriteRenderer.enabled = false;
        platformCollider.enabled = false;
    }

    private void Respawn()
    {
        state = PlatformState.Idle;

        rb.position = startPosition;
        transform.position = startPosition;

        spriteRenderer.enabled = true;
        platformCollider.enabled = true;

        SetPropeller(true);
    }

    private void SetPropeller(bool on)
    {
        if (animator != null) animator.SetBool(IsOnHash, on);
    }
}