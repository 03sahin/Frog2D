using UnityEngine;

// SnailShell: Salyangozdan geriye kalan, tekmelenebilen kabuk.
// - Dururken: karakter dokunursa (yandan ya da üstten) karakterden uzağa doğru tekmelenir
// - Kayarken: üstüne basılırsa durur, yandan çarpan karakteri öldürür, yolundaki düşmanları öldürür, duvardan seker
// - Görsel: kabuğun ağzı her zaman gittiği yöne bakar
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class SnailShell : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Kayma")]
    [SerializeField] private float slideSpeed = 10f;
    [SerializeField] private float kickGraceTime = 0.25f;

    [Header("Algılama")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float wallCheckDistance = 0.1f;

    [Header("Etkileşim")]
    [SerializeField] private float playerBounceForce = 10f;
    [SerializeField] private float topContactTolerance = 0.2f;
    [SerializeField] private int kickScore = 50;

    [Header("Görsel")]                                     // YENİ
    [SerializeField] private bool spriteFacesLeft = true;   // YENİ: Kabuk görselinin ağzı varsayılan olarak SOLA mı bakıyor?

    [Header("Temizlik")]
    [SerializeField] private float destroyBelowY = -30f;

    private static readonly int TopHitHash = Animator.StringToHash("TopHit");
    private static readonly int WallHitHash = Animator.StringToHash("WallHit");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private Animator animator;
    private SpriteRenderer spriteRenderer; // YENİ

    private bool isSliding;
    private float direction = -1f;        // YENİ: Varsayılan yön sol (görselin baktığı yön)
    private float graceUntil;

    public bool IsSliding => isSliding;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>(); // YENİ

        graceUntil = Time.time + kickGraceTime;
        UpdateFacing(); // YENİ: Başlangıç yönünü uygula
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Kayma, duvardan sekme ve düşman öldürme
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        if (transform.position.y < destroyBelowY)
        {
            Destroy(gameObject);
            return;
        }

        if (!isSliding)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        // Önünde duvar varsa geri sek
        if (WallAhead())
        {
            direction *= -1f;
            UpdateFacing();
            if (animator != null) animator.SetTrigger(WallHitHash);

            // YENİ: Ses ve sarsıntı sadece kabuk ekranda görünüyorsa
            if (IsOnScreen())
            {
                SFX.Play(SoundType.BoxHit);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.15f);
            }
        }

        // Yolundaki düşmanları öldür
        Bounds b = boxCollider.bounds;
        Collider2D[] hits = Physics2D.OverlapBoxAll(b.center, b.size * 1.05f, 0f, enemyLayer);
        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.Kill();
            }
        }

        rb.linearVelocity = new Vector2(direction * slideSpeed, rb.linearVelocity.y);
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: IsOnScreen(): Kabuk şu an oyun kamerasının görüş alanında mı?
    // ─────────────────────────────────────────────────────────────
    private bool IsOnScreen()
    {
        Camera cam = Camera.main; // Sahnedeki "MainCamera" etiketli kamera
        if (cam == null) return true; // Kamera bulunamazsa güvenli tarafta kal

        // Dünya konumunu ekran oranına çevir: (0,0) sol alt, (1,1) sağ üst
        Vector3 viewport = cam.WorldToViewportPoint(transform.position);

        // Kenarlarda küçük bir pay (%5) bırak: kabuk ekranın hemen kenarındayken de sayılsın
        const float margin = 0.05f;

        return viewport.x > -margin && viewport.x < 1f + margin
            && viewport.y > -margin && viewport.y < 1f + margin;
    }

    // ─────────────────────────────────────────────────────────────
    // OnCollisionEnter2D(): Karakterle temas
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;

        PlayerHealth health = collision.collider.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;

        Transform player = collision.collider.transform;

        bool fromAbove = collision.collider.bounds.min.y >= boxCollider.bounds.max.y - topContactTolerance;

        if (fromAbove)
        {
            PlayerMovement movement = collision.collider.GetComponent<PlayerMovement>();
            if (movement != null) movement.Bounce(playerBounceForce);

            if (animator != null) animator.SetTrigger(TopHitHash);
            SFX.Play(SoundType.Stomp);

            if (isSliding) Stop();
            else Kick(AwayFrom(player));
            return;
        }

        if (!isSliding)
        {
            Kick(AwayFrom(player));
        }
        else if (Time.time >= graceUntil && health != null)
        {
            health.Die();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────
    private void Kick(float newDirection)
    {
        isSliding = true;
        direction = newDirection;
        UpdateFacing(); // YENİ: Tekmelenince ağzı gideceği yöne dönsün
        graceUntil = Time.time + kickGraceTime;

        if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(kickScore);
        SFX.Play(SoundType.BoxHit);
    }

    private void Stop()
    {
        isSliding = false;
        graceUntil = Time.time + kickGraceTime;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: UpdateFacing(): Kabuğun ağzını hareket yönüne çevirir.
    // Görsel sola bakıyorsa: sağa giderken çevir. Görsel sağa bakıyorsa: sola giderken çevir.
    // ─────────────────────────────────────────────────────────────
    private void UpdateFacing()
    {
        if (spriteRenderer == null) return;

        bool movingRight = direction > 0f;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
    }

    private float AwayFrom(Transform player)
    {
        float difference = transform.position.x - player.position.x;
        return difference >= 0f ? 1f : -1f;
    }

    // ─────────────────────────────────────────────────────────────
    // WallAhead(): Önünde duvar var mı? Çarptığı şey kırılabilir bir bloksa ona vuruş uygular.
    // ─────────────────────────────────────────────────────────────
    private bool WallAhead()
    {
        Bounds b = boxCollider.bounds;
        float frontX = direction > 0f ? b.max.x : b.min.x;

        // RaycastHit2D: Işın neye çarptığının bilgisini de verir (sadece "evet/hayır" değil)
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(frontX, b.center.y), Vector2.right * direction, wallCheckDistance, groundLayer);
        if (hit.collider == null) return false;

        // YENİ: Çarptığımız şey kırılabilir bir blok mu? Öyleyse yandan vur.
        BreakableBlock block = hit.collider.GetComponent<BreakableBlock>();
        if (block != null)
        {
            block.Hit(true);
        }

        return true; // Duvar olarak da davran (kabuk seker)
    }
}