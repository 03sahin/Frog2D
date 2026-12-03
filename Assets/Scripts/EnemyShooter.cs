using System.Collections;
using UnityEngine;

// EnemyShooter: Karakter görüş alanına girince saldırı animasyonunu oynatıp mermi atan düşman davranışı.
// - Facing: Baktığı yöne yatay ateş (Plant, Trunk)
// - Down: Aşağı ateş (Bee)
// Düşmanın üzerinde EnemyPatrol varsa ateş ederken onu kısa süre durdurur (Trunk).
public class EnemyShooter : MonoBehaviour
{
    public enum ShootDirection
    {
        Facing, // Baktığı yöne
        Down    // Aşağı
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Mermi")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;               // Merminin çıkacağı nokta (çocuk obje). Görsel varsayılan yöndeyken yerleştirilmeli
    [SerializeField] private ShootDirection shootDirection = ShootDirection.Facing;

    [Header("Zamanlama")]
    [SerializeField] private float fireInterval = 2f;           // İki atış arasındaki süre
    [SerializeField] private float attackWindup = 0.3f;         // Attack animasyonu başladıktan kaç saniye sonra mermi çıksın
    [SerializeField] private float attackDuration = 0.6f;       // Attack animasyonunun toplam süresi (yürüyen düşman bu süre durur)

    [Header("Algılama")]
    [SerializeField] private float detectRange = 8f;            // Atış yönünde ne kadar uzağı görür
    [SerializeField] private float detectWidth = 1.5f;          // Atış çizgisinin iki yanında ne kadar genişliği görür

    [Header("Görsel")]
    [SerializeField] private bool spriteFacesLeft = true;

    private static readonly int AttackHash = Animator.StringToHash("Attack");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private EnemyPatrol patrol;

    private Transform player;
    private PlayerHealth playerHealth;

    private float cooldown;
    private bool isAttacking;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        patrol = GetComponent<EnemyPatrol>(); // Yoksa null kalır, sorun değil
    }

    private void Start()
    {
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null) player = playerHealth.transform;

        // Sahnedeki atıcılar aynı anda ateş etmesin diye ilk bekleme rastgele
        cooldown = Random.Range(0.5f, fireInterval);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isAttacking = false;
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Bekleme süresi dolduysa ve karakter görüş alanındaysa saldır
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        if (isAttacking) return;

        cooldown -= Time.deltaTime;

        if (cooldown <= 0f && PlayerInSight())
        {
            StartCoroutine(AttackRoutine());
            cooldown = fireInterval;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // AttackRoutine(): Animasyon → doğru anda ateş → animasyonun bitmesini bekle
    // ─────────────────────────────────────────────────────────────
    private IEnumerator AttackRoutine()
    {
        isAttacking = true;

        if (patrol != null) patrol.PauseFor(attackDuration); // Yürüyorsa ateş ederken dursun
        if (animator != null) animator.SetTrigger(AttackHash);

        yield return new WaitForSeconds(attackWindup);
        Fire();

        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - attackWindup));
        isAttacking = false;
    }

    // ─────────────────────────────────────────────────────────────
    // Fire(): Mermiyi oluştur ve fırlat
    // ─────────────────────────────────────────────────────────────
    private void Fire()
    {
        if (bulletPrefab == null) return;

        Vector2 direction = GetShootDirection();
        Vector3 spawnPosition = GetFirePosition();

        GameObject bulletObject = Instantiate(bulletPrefab, spawnPosition, Quaternion.identity);
        Bullet bullet = bulletObject.GetComponent<Bullet>();
        if (bullet != null) bullet.Launch(direction);
    }

    // ─────────────────────────────────────────────────────────────
    // YÖN VE KONUM HESAPLARI
    // ─────────────────────────────────────────────────────────────

    // Görsel çevrilmemişse (flipX kapalı) düşman varsayılan yönüne bakıyor demektir
    private bool IsFacingRight()
    {
        bool flipped = spriteRenderer != null && spriteRenderer.flipX;
        return spriteFacesLeft ? flipped : !flipped;
    }

    private Vector2 GetShootDirection()
    {
        if (shootDirection == ShootDirection.Down) return Vector2.down;
        return IsFacingRight() ? Vector2.right : Vector2.left;
    }

    // Ateş noktası: düşman görseli çevrildiyse (flipX) ateş noktasının yatay konumu da aynalanır.
    // (Çocuk objeler flipX ile kendiliğinden dönmez, bu yüzden hesapla aynalıyoruz)
    private Vector3 GetFirePosition()
    {
        if (firePoint == null) return transform.position;

        Vector3 offset = firePoint.localPosition;
        bool flipped = spriteRenderer != null && spriteRenderer.flipX;
        if (flipped) offset.x = -offset.x;

        return transform.position + offset;
    }

    // Karakter atış çizgisinin önünde, menzil ve genişlik içinde mi?
    private bool PlayerInSight()
    {
        if (player == null) return false;
        if (playerHealth != null && playerHealth.IsDead) return false;

        Vector2 toPlayer = player.position - transform.position;
        Vector2 direction = GetShootDirection();

        // Dot (iç çarpım): karakter atış yönünde ne kadar ileride? (negatifse arkada)
        float along = Vector2.Dot(toPlayer, direction);

        // Atış çizgisine dik uzaklık (yatay atışta dikey fark, dikey atışta yatay fark)
        float across = Mathf.Abs(toPlayer.x * direction.y - toPlayer.y * direction.x);

        return along > 0f && along <= detectRange && across <= detectWidth;
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde görüş alanını çiz (turuncu kutu) ve ateş noktasını göster
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        Vector2 direction = GetShootDirection();
        Vector3 center = transform.position + (Vector3)(direction * detectRange / 2f);
        Vector3 size = Mathf.Abs(direction.x) > 0f
            ? new Vector3(detectRange, detectWidth * 2f, 0f)
            : new Vector3(detectWidth * 2f, detectRange, 0f);

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireCube(center, size);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(GetFirePosition(), 0.1f);
    }
}