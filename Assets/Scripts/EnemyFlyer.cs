using UnityEngine;

// EnemyFlyer: Yerçekimsiz uçan düşman.
// Başlangıç noktası etrafında, seçilen eksende (yatay veya dikey) gidip gelir ve diğer eksende hafifçe salınır.
// Menzilin sonunda veya önünde duvar/zemin görünce yön değiştirir.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class EnemyFlyer : MonoBehaviour
{
    // "enum" ile kendi seçenek listemizi tanımlıyoruz. Inspector'da açılır menü olarak görünür.
    public enum FlyAxis
    {
        Horizontal, // Yatay: sağa sola
        Vertical    // Dikey: yukarı aşağı
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Uçuş Yolu")]
    [SerializeField] private FlyAxis axis = FlyAxis.Horizontal;
    [SerializeField] private float speed = 2.5f;            // Ana eksendeki uçuş hızı
    [SerializeField] private float range = 4f;              // Başlangıçtan her iki yöne en fazla kaç birim gidecek
    [SerializeField] private bool startPositive = false;    // Yatayda sağa / dikeyde yukarı başlasın mı?

    [Header("Salınım")]
    [SerializeField] private float bobAmplitude = 0.2f;     // Diğer eksendeki salınımın büyüklüğü
    [SerializeField] private float bobFrequency = 4f;       // Salınımın hızı

    [Header("Algılama")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float wallCheckDistance = 0.2f;

    [Header("Görsel")]
    [SerializeField] private bool spriteFacesLeft = true;

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private SpriteRenderer spriteRenderer;

    private Vector2 startPosition;
    private float direction; // +1 (sağ/yukarı) veya -1 (sol/aşağı)

    // ─────────────────────────────────────────────────────────────
    // Awake()
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        startPosition = transform.position;
        direction = startPositive ? 1f : -1f;

        rb.gravityScale = 0f; // Uçan düşman: yerçekimi yok

        UpdateFacing();
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Uçuş
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        // Salınım için sinüs dalgası (-1 ile +1 arası) × büyüklük
        float bob = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;

        if (axis == FlyAxis.Horizontal)
        {
            // ── YATAY UÇUŞ ──
            float offset = rb.position.x - startPosition.x;
            if (ReachedEnd(offset) || ObstacleAhead(Vector2.right))
            {
                Turn();
            }

            // Dikeyde başlangıç yüksekliği etrafında salın
            float targetY = startPosition.y + bob;
            float verticalSpeed = (targetY - rb.position.y) * 8f;

            rb.linearVelocity = new Vector2(direction * speed, verticalSpeed);
        }
        else
        {
            // ── DİKEY UÇUŞ ──
            float offset = rb.position.y - startPosition.y;
            if (ReachedEnd(offset) || ObstacleAhead(Vector2.up))
            {
                Turn();
            }

            // Yatayda başlangıç noktası etrafında salın
            float targetX = startPosition.x + bob;
            float horizontalSpeed = (targetX - rb.position.x) * 8f;

            rb.linearVelocity = new Vector2(horizontalSpeed, direction * speed);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────

    // Menzilin sonuna geldi mi? (Pozitif yöndeyken +range'e, negatif yöndeyken -range'e ulaştıysa)
    private bool ReachedEnd(float offset)
    {
        return (direction > 0f && offset >= range) || (direction < 0f && offset <= -range);
    }

    // Gidiş yönünde duvar/zemin/tavan var mı?
    // axisVector: yatayda Vector2.right, dikeyde Vector2.up. direction ile çarpılınca gerçek yön olur.
    private bool ObstacleAhead(Vector2 axisVector)
    {
        Bounds b = boxCollider.bounds;
        Vector2 rayDirection = axisVector * direction;

        // Işının başlangıcı: gidiş yönündeki kenarın ortası
        Vector2 origin = (Vector2)b.center + Vector2.Scale(rayDirection, (Vector2)b.extents);

        return Physics2D.Raycast(origin, rayDirection, wallCheckDistance, groundLayer);
    }

    private void Turn()
    {
        direction *= -1f;
        UpdateFacing();
    }

    // Sadece yatay uçuşta görseli yöne çevir (dikeyde kuş hep aynı yöne bakar)
    private void UpdateFacing()
    {
        if (spriteRenderer == null || axis != FlyAxis.Horizontal) return;

        bool movingRight = direction > 0f;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde uçuş yolunu çiz (yeşil çizgi)
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? (Vector3)startPosition : transform.position;
        Vector3 axisVector = axis == FlyAxis.Horizontal ? Vector3.right : Vector3.up;

        Gizmos.color = Color.green;
        Gizmos.DrawLine(center - axisVector * range, center + axisVector * range);
    }
}