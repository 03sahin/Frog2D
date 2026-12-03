using System.Collections;
using UnityEngine;

// EnemyPatrol: Sağa sola yürüyen, önünde duvar veya uçurum görünce kısa bir süre durup geri dönen düşman.
// Dışarıdan kontrol: MoveSpeed (hız), PauseFor (kısa süre durdur), SetDirection (yön ver)
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class EnemyPatrol : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Hareket")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private bool startMovingRight = false;
    [SerializeField] private float waitAtTurn = 0.5f;

    [Header("Algılama")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float wallCheckDistance = 0.1f;
    [SerializeField] private float ledgeCheckDistance = 0.5f;

    [Header("Görsel")]
    [SerializeField] private bool spriteFacesLeft = true;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private float direction;
    private bool isWaiting;
    private float pauseTimer;   // YENİ: Dışarıdan istenen duraklamanın kalan süresi

    // YENİ: Yürüme hızı dışarıdan okunabilir ve değiştirilebilir (örn. öfkelenen domuz)
    public float MoveSpeed
    {
        get => moveSpeed;
        set => moveSpeed = value;
    }

    // ─────────────────────────────────────────────────────────────
    // Awake()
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

    private void Update()
    {
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
        }
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Hareket ve dönme kararı
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        // YENİ: Dışarıdan duraklatıldıysa süre bitene kadar yerinde dur
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (isWaiting)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (ShouldTurn())
        {
            StartCoroutine(TurnAround());
            return;
        }

        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: PauseFor(): Düşmanı belirtilen süre yerinde durdurur
    // ─────────────────────────────────────────────────────────────
    public void PauseFor(float seconds)
    {
        pauseTimer = Mathf.Max(pauseTimer, seconds);
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: SetDirection(): Yürüme yönünü dışarıdan ayarlar (pozitif = sağ, negatif = sol)
    // ─────────────────────────────────────────────────────────────
    public void SetDirection(float newDirection)
    {
        direction = newDirection >= 0f ? 1f : -1f;
        UpdateFacing();
    }

    // ─────────────────────────────────────────────────────────────
    // ShouldTurn(): Önümüzde duvar ya da uçurum var mı?
    // ─────────────────────────────────────────────────────────────
    private bool ShouldTurn()
    {
        Bounds bounds = boxCollider.bounds;
        float frontX = direction > 0f ? bounds.max.x : bounds.min.x;

        bool isGrounded = Physics2D.Raycast(bounds.center, Vector2.down, bounds.extents.y + 0.1f, groundLayer);
        if (!isGrounded) return false;

        Vector2 wallRayStart = new Vector2(frontX, bounds.center.y);
        bool wallAhead = Physics2D.Raycast(wallRayStart, Vector2.right * direction, wallCheckDistance, groundLayer);

        Vector2 ledgeRayStart = new Vector2(frontX + direction * 0.05f, bounds.min.y);
        bool groundAhead = Physics2D.Raycast(ledgeRayStart, Vector2.down, ledgeCheckDistance, groundLayer);

        return wallAhead || !groundAhead;
    }

    private IEnumerator TurnAround()
    {
        isWaiting = true;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        yield return new WaitForSeconds(waitAtTurn);

        direction *= -1f;
        UpdateFacing();

        isWaiting = false;
    }

    private void UpdateFacing()
    {
        if (spriteRenderer == null) return;
        bool movingRight = direction > 0f;
        spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isWaiting = false;
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col == null) return;

        Bounds bounds = col.bounds;
        float dir = Application.isPlaying ? direction : (startMovingRight ? 1f : -1f);
        float frontX = dir > 0f ? bounds.max.x : bounds.min.x;

        Gizmos.color = Color.red;
        Vector3 wallStart = new Vector3(frontX, bounds.center.y, 0f);
        Gizmos.DrawLine(wallStart, wallStart + Vector3.right * dir * wallCheckDistance);

        Gizmos.color = Color.yellow;
        Vector3 ledgeStart = new Vector3(frontX + dir * 0.05f, bounds.min.y, 0f);
        Gizmos.DrawLine(ledgeStart, ledgeStart + Vector3.down * ledgeCheckDistance);
    }
}