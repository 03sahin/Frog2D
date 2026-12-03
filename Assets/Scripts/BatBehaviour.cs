using UnityEngine;

// BatBehaviour: Tavanda uyuyan, karakter yaklaşınca uyanıp kovalayan, uzaklaşınca tavanına dönen yarasa.
// Durumlar: Uyuyor → Uyanıyor → Kovalıyor ⇄ Dönüyor → Yerleşiyor → Uyuyor
[RequireComponent(typeof(Rigidbody2D))]
public class BatBehaviour : MonoBehaviour
{
    // Yarasanın olası durumları (sadece bu script içinde kullanıldığı için "private")
    private enum BatState
    {
        Sleeping,   // Tavanda uyuyor
        Waking,     // Tavandan ayrılıyor
        Chasing,    // Karakteri kovalıyor
        Returning,  // Evine dönüyor
        Landing     // Tavana tutunuyor
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Algılama")]
    [SerializeField] private float wakeRange = 5f;   // Karakter evine bu kadar yaklaşınca uyanır
    [SerializeField] private float loseRange = 9f;   // Karakter evinden bu kadar uzaklaşınca kovalamayı bırakır

    [Header("Uçuş")]
    [SerializeField] private float chaseSpeed = 3f;      // Kovalama hızı (karakterden yavaş: kaçılabilsin)
    [SerializeField] private float returnSpeed = 2.5f;   // Eve dönüş hızı
    [SerializeField] private float acceleration = 10f;   // Hız değişiminin keskinliği (küçük = daha kavisli dönüşler)

    [Header("Animasyon Süreleri")]
    [SerializeField] private float wakeDuration = 0.35f; // Ceiling Out animasyonunun süresi
    [SerializeField] private float landDuration = 0.35f; // Ceiling In animasyonunun süresi

    [Header("Görsel")]
    [SerializeField] private bool spriteFacesLeft = true;

    private static readonly int IsAwakeHash = Animator.StringToHash("isAwake");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private Transform player;
    private PlayerHealth playerHealth;

    private Vector2 homePosition;   // Tavandaki yeri (başlangıç konumu)
    private BatState state = BatState.Sleeping;
    private float stateTimer;       // Uyanma ve yerleşme animasyonları için geri sayım

    // ─────────────────────────────────────────────────────────────
    // Awake / Start
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        homePosition = transform.position;
        rb.gravityScale = 0f; // Uçan düşman
    }

    private void Start()
    {
        // Sahnedeki karakteri bul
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
            // ── UYUYOR ──
            case BatState.Sleeping:
                StayAtHome();

                if (PlayerIsNear(wakeRange))
                {
                    SetAwake(true);                // Animasyon: Idle → Ceiling Out
                    stateTimer = wakeDuration;
                    state = BatState.Waking;
                }
                break;

            // ── UYANIYOR ──
            case BatState.Waking:
                rb.linearVelocity = Vector2.zero;
                stateTimer -= Time.fixedDeltaTime;

                if (stateTimer <= 0f)
                {
                    state = BatState.Chasing;      // Animasyon kendiliğinden Flying'e geçer
                }
                break;

            // ── KOVALIYOR ──
            case BatState.Chasing:
                if (!PlayerIsNear(loseRange))
                {
                    state = BatState.Returning;    // Karakter uzaklaştı veya öldü
                    break;
                }

                FlyTowards(player.position, chaseSpeed);
                break;

            // ── DÖNÜYOR ──
            case BatState.Returning:
                if (PlayerIsNear(wakeRange))
                {
                    state = BatState.Chasing;      // Karakter yine yaklaştı: kovalamaya devam
                    break;
                }

                FlyTowards(homePosition, returnSpeed);

                // Eve vardı mı?
                if (Vector2.Distance(rb.position, homePosition) < 0.1f)
                {
                    StayAtHome();
                    SetAwake(false);               // Animasyon: Flying → Ceiling In
                    stateTimer = landDuration;
                    state = BatState.Landing;
                }
                break;

            // ── YERLEŞİYOR ──
            case BatState.Landing:
                StayAtHome();
                stateTimer -= Time.fixedDeltaTime;

                if (stateTimer <= 0f)
                {
                    state = BatState.Sleeping;     // Animasyon kendiliğinden Idle'a geçer
                }
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────

    // Karakter yaşıyor ve yarasanın EVİNE belirtilen mesafeden yakın mı?
    // (Mesafeyi yarasanın kendisine değil evine göre ölçüyoruz: böylece yarasa sonsuza kadar uzaklara kovalamaz)
    private bool PlayerIsNear(float range)
    {
        if (player == null) return false;
        if (playerHealth != null && playerHealth.IsDead) return false;

        return Vector2.Distance(player.position, homePosition) <= range;
    }

    // Hedefe doğru yumuşak dönüşlerle uç
    private void FlyTowards(Vector2 target, float speed)
    {
        // İstenen hız: hedef yönünde, "speed" büyüklüğünde
        Vector2 desiredVelocity = (target - rb.position).normalized * speed;

        // Mevcut hızı istenen hıza doğru kademeli değiştir
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desiredVelocity, acceleration * Time.fixedDeltaTime);

        FaceDirection(desiredVelocity.x);
    }

    // Evinde sabit dur (karakter iterse bile yerinden kaymasın)
    private void StayAtHome()
    {
        rb.linearVelocity = Vector2.zero;
        rb.position = homePosition;
    }

    private void SetAwake(bool awake)
    {
        if (animator != null) animator.SetBool(IsAwakeHash, awake);
    }

    // Yatay hareket yönüne bak (çok küçük hızlarda çevirme, titremesin)
    private void FaceDirection(float horizontalVelocity)
    {
        if (spriteRenderer == null || Mathf.Abs(horizontalVelocity) < 0.05f) return;

        bool movingRight = horizontalVelocity > 0f;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde mesafeleri çiz: sarı = uyanma, kırmızı = vazgeçme
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? (Vector3)homePosition : transform.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, wakeRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, loseRange);
    }
}