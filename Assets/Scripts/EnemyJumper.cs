using System.Collections;
using UnityEngine;

// EnemyJumper: Zıplayarak hareket eden düşman.
// Döngü: Yerde koş/bekle → (hazırlan) → zıpla → havada uç → yere in → başa dön
// - Bunny: yerde koşar, ileri doğru zıplar
// - Duck: yerinde bekler, çömelip dik zıplar
// Duvar ve uçurum görünce yön değiştirir.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class EnemyJumper : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Yerde")]
    [SerializeField] private float groundTime = 1f;          // Zıplamadan önce yerde geçireceği süre
    [SerializeField] private float groundMoveSpeed = 2f;     // Yerdeyken koşma hızı (0 = yerinde bekler)

    [Header("Zıplama")]
    [SerializeField] private float anticipationTime = 0f;    // Zıplamadan önce çömelme süresi (0 = hazırlanmadan zıplar)
    [SerializeField] private float jumpForce = 10f;          // Yukarı zıplama gücü
    [SerializeField] private float jumpForwardSpeed = 3f;    // Zıplarken ileri hız (0 = dik zıplar)

    [Header("Yön ve Algılama")]
    [SerializeField] private bool startMovingRight = false;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float wallCheckDistance = 0.1f;    // Yerde yürürken duvar ışını uzunluğu
    [SerializeField] private float ledgeCheckDistance = 0.5f;   // Yerde yürürken uçurum ışını uzunluğu
    [SerializeField] private float landingCheckDistance = 1.5f; // Zıplamadan önce "ileride inecek yer var mı?" kontrolünün mesafesi

    [Header("Görsel")]
    [SerializeField] private bool spriteFacesLeft = true;

    // Animator parametre numaraları (her iki düşmanın controller'ında da bu 4 parametre olmalı)
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int YVelocityHash = Animator.StringToHash("yVelocity");
    private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
    private static readonly int IsAnticipatingHash = Animator.StringToHash("isAnticipating");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private float direction;       // Sağ = +1, sol = -1
    private bool isAnticipating;   // Şu an zıplamaya hazırlanıyor mu?

    // ─────────────────────────────────────────────────────────────
    // Awake(): Bileşenleri bul
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        direction = startMovingRight ? 1f : -1f;
        UpdateFacing();
    }

    // ─────────────────────────────────────────────────────────────
    // OnEnable / OnDisable: Script açılınca davranış döngüsünü başlat, kapanınca (ölünce) durdur
    // ─────────────────────────────────────────────────────────────
    private void OnEnable()
    {
        StartCoroutine(BehaviourLoop());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isAnticipating = false;
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Animasyon parametrelerini güncelle
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        if (animator == null) return;

        animator.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
        animator.SetFloat(YVelocityHash, rb.linearVelocity.y);
        animator.SetBool(IsGroundedHash, IsGrounded());
        animator.SetBool(IsAnticipatingHash, isAnticipating);
    }

    // ─────────────────────────────────────────────────────────────
    // BehaviourLoop(): Sonsuz davranış döngüsü
    // ─────────────────────────────────────────────────────────────
    private IEnumerator BehaviourLoop()
    {
        // Oyun başında yere düşmesini bekle
        while (!IsGrounded())
        {
            yield return new WaitForFixedUpdate();
        }

        while (true) // Script kapanana kadar tekrar et
        {
            // ── 1) YERDE: Koş (veya bekle) ──
            float timer = 0f;
            while (timer < groundTime)
            {
                if (groundMoveSpeed > 0f && (WallAhead(wallCheckDistance) || !GroundAhead(ledgeCheckDistance)))
                {
                    Turn(); // Yürürken duvar/uçurum görürse dön
                }

                rb.linearVelocity = new Vector2(direction * groundMoveSpeed, rb.linearVelocity.y);

                timer += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            // Dur
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            // ── 2) ZIPLAMADAN ÖNCE YÖN KONTROLÜ ──
            // İleri zıplayacaksa: önünde duvar var mı, ya da inecek yerde zemin yok mu?
            if (jumpForwardSpeed > 0f && (WallAhead(landingCheckDistance) || !LandingSpotAhead()))
            {
                Turn();
            }

            // ── 3) HAZIRLANMA (çömelme) ──
            if (anticipationTime > 0f)
            {
                isAnticipating = true;
                yield return new WaitForSeconds(anticipationTime);
                isAnticipating = false;
            }

            // ── 4) ZIPLAMA ──
            rb.linearVelocity = new Vector2(direction * jumpForwardSpeed, jumpForce);

            // Yerden ayrılması için kısa bir süre bekle (yoksa ilk karede hâlâ "yerde" sayılabilir)
            yield return new WaitForSeconds(0.1f);

            // ── 5) HAVADA: Yere inene kadar bekle ──
            while (!IsGrounded())
            {
                yield return new WaitForFixedUpdate();
            }

            // İndi: kaymaması için yatay hızı sıfırla
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // ALGILAMA IŞINLARI
    // ─────────────────────────────────────────────────────────────

    // Yerde mi? Gövdenin ortasından aşağı doğru ışın
    private bool IsGrounded()
    {
        Bounds b = boxCollider.bounds;
        return Physics2D.Raycast(b.center, Vector2.down, b.extents.y + 0.1f, groundLayer);
    }

    // Önünde (belirtilen mesafede) duvar var mı?
    private bool WallAhead(float distance)
    {
        Bounds b = boxCollider.bounds;
        float frontX = direction > 0f ? b.max.x : b.min.x;
        return Physics2D.Raycast(new Vector2(frontX, b.center.y), Vector2.right * direction, distance, groundLayer);
    }

    // Hemen önünde zemin var mı? (yürürken uçurum kontrolü)
    private bool GroundAhead(float distance)
    {
        Bounds b = boxCollider.bounds;
        float frontX = direction > 0f ? b.max.x : b.min.x;
        return Physics2D.Raycast(new Vector2(frontX + direction * 0.05f, b.min.y), Vector2.down, distance, groundLayer);
    }

    // Zıplayınca ineceği yerde zemin var mı? (landingCheckDistance kadar ileriden aşağı, 3 birim uzunluğunda ışın)
    private bool LandingSpotAhead()
    {
        Bounds b = boxCollider.bounds;
        float frontX = direction > 0f ? b.max.x : b.min.x;
        Vector2 start = new Vector2(frontX + direction * landingCheckDistance, b.center.y);
        return Physics2D.Raycast(start, Vector2.down, 3f, groundLayer);
    }

    // ─────────────────────────────────────────────────────────────
    // YÖN
    // ─────────────────────────────────────────────────────────────
    private void Turn()
    {
        direction *= -1f;
        UpdateFacing();
    }

    private void UpdateFacing()
    {
        if (spriteRenderer == null) return;
        bool movingRight = direction > 0f;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde ışınları çiz (kırmızı = duvar, sarı = uçurum, camgöbeği = iniş noktası)
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col == null) return;

        Bounds b = col.bounds;
        float dir = Application.isPlaying ? direction : (startMovingRight ? 1f : -1f);
        float frontX = dir > 0f ? b.max.x : b.min.x;

        Gizmos.color = Color.red;
        Vector3 wallStart = new Vector3(frontX, b.center.y, 0f);
        Gizmos.DrawLine(wallStart, wallStart + Vector3.right * dir * landingCheckDistance);

        Gizmos.color = Color.yellow;
        Vector3 ledgeStart = new Vector3(frontX + dir * 0.05f, b.min.y, 0f);
        Gizmos.DrawLine(ledgeStart, ledgeStart + Vector3.down * ledgeCheckDistance);

        Gizmos.color = Color.cyan;
        Vector3 landStart = new Vector3(frontX + dir * landingCheckDistance, b.center.y, 0f);
        Gizmos.DrawLine(landStart, landStart + Vector3.down * 3f);
    }
}