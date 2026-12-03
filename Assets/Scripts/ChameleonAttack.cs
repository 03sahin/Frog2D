using System.Collections;
using UnityEngine;

// ChameleonAttack: Karakter önüne ve dil menziline girince durup dilini fırlatan bukalemun.
// Dilin vuruş alanı (Trap etiketli trigger) sadece dilin dışarıda olduğu kısa anda açıktır.
// Yürüme işi EnemyPatrol'de; saldırırken onu kısa süre durdurur.
[RequireComponent(typeof(EnemyPatrol))]
public class ChameleonAttack : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Dil")]
    [SerializeField] private Collider2D tongueHitbox;      // Dilin uzandığı yerdeki trigger (TongueHitbox çocuk objesi)

    [Header("Algılama")]
    [SerializeField] private float attackRange = 2.5f;     // Dilin yetişebileceği mesafe
    [SerializeField] private float detectHeight = 0.8f;    // Karakter dikeyde en fazla ne kadar farklı olabilir

    [Header("Zamanlama (Attack animasyonuna göre)")]
    [SerializeField] private float tongueStart = 0.25f;    // Animasyon başladıktan kaç sn sonra dil dışarıda
    [SerializeField] private float tongueEnd = 0.45f;      // Kaç sn sonra dil tekrar içeride
    [SerializeField] private float attackDuration = 0.6f;  // Attack animasyonunun toplam süresi
    [SerializeField] private float cooldownTime = 1.2f;    // İki saldırı arası bekleme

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
    private float hitboxBaseX;   // Dil kutusunun varsayılan yöndeki yatay konumu

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        patrol = GetComponent<EnemyPatrol>();

        if (tongueHitbox != null)
        {
            hitboxBaseX = tongueHitbox.transform.localPosition.x; // Inspector'da yerleştirdiğin konum
            tongueHitbox.enabled = false;                          // Başta kapalı
        }
    }

    private void Start()
    {
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (playerHealth != null) player = playerHealth.transform;
    }

    private void OnDisable()
    {
        // Ölünce (veya script kapanınca) saldırıyı yarıda kes, dil kutusunu kapat
        StopAllCoroutines();
        isAttacking = false;
        if (tongueHitbox != null) tongueHitbox.enabled = false;
    }

    // ─────────────────────────────────────────────────────────────
    // Update()
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        UpdateHitboxSide();

        if (isAttacking) return;

        cooldown -= Time.deltaTime;
        if (cooldown <= 0f && PlayerInFront())
        {
            StartCoroutine(AttackRoutine());
        }
    }

    // ─────────────────────────────────────────────────────────────
    // AttackRoutine(): Dur → animasyon → dil dışarıda (kutu açık) → dil içeride (kutu kapalı) → bekle
    // ─────────────────────────────────────────────────────────────
    private IEnumerator AttackRoutine()
    {
        isAttacking = true;

        patrol.PauseFor(attackDuration);
        if (animator != null) animator.SetTrigger(AttackHash);

        yield return new WaitForSeconds(tongueStart);
        if (tongueHitbox != null) tongueHitbox.enabled = true;    // 👅 Dil dışarıda: tehlikeli!

        yield return new WaitForSeconds(tongueEnd - tongueStart);
        if (tongueHitbox != null) tongueHitbox.enabled = false;   // Dil içeride: güvenli

        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - tongueEnd));

        isAttacking = false;
        cooldown = cooldownTime;
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────

    private bool IsFacingRight()
    {
        bool flipped = spriteRenderer != null && spriteRenderer.flipX;
        return spriteFacesLeft ? flipped : !flipped;
    }

    // Dil kutusunu bukalemunun baktığı tarafa taşı.
    // (flipX sadece görseli çevirir, çocuk objeleri çevirmez. Bu yüzden konumu biz aynalıyoruz.)
    private void UpdateHitboxSide()
    {
        if (tongueHitbox == null) return;

        bool flipped = spriteRenderer != null && spriteRenderer.flipX;
        Vector3 position = tongueHitbox.transform.localPosition;
        position.x = flipped ? -hitboxBaseX : hitboxBaseX;
        tongueHitbox.transform.localPosition = position;
    }

    // Karakter baktığı yönde, dil menzilinde ve yaklaşık aynı yükseklikte mi?
    private bool PlayerInFront()
    {
        if (player == null) return false;
        if (playerHealth != null && playerHealth.IsDead) return false;

        Vector2 toPlayer = player.position - transform.position;
        float direction = IsFacingRight() ? 1f : -1f;
        float along = toPlayer.x * direction;

        return along > 0f && along <= attackRange && Mathf.Abs(toPlayer.y) <= detectHeight;
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde saldırı menzilini çiz (kırmızı kutu)
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        float direction = IsFacingRight() ? 1f : -1f;
        Vector3 center = transform.position + Vector3.right * direction * attackRange / 2f;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(center, new Vector3(attackRange, detectHeight * 2f, 0f));
    }
}