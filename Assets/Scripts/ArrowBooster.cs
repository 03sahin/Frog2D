using System.Collections;
using UnityEngine;

// ArrowBooster: Havada süzülen ok. Karakter dokununca onu yukarı fırlatır ve çift zıplamasını yeniler.
// Sonra kaybolur ve belirli bir süre sonra tekrar belirir.
public class ArrowBooster : MonoBehaviour
{
    [SerializeField] private float launchForce = 16f;   // Fırlatma gücü
    [SerializeField] private float hideDelay = 0.3f;    // Hit animasyonu oynadıktan kaç sn sonra kaybolsun
    [SerializeField] private float respawnTime = 2f;    // Kaybolduktan kaç sn sonra geri gelsin

    private static readonly int HitHash = Animator.StringToHash("Hit");

    private SpriteRenderer spriteRenderer;
    private Collider2D arrowCollider;
    private Animator animator;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        arrowCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerMovement movement = other.GetComponent<PlayerMovement>();
        if (movement == null) return;

        // Fırlat (çift zıplama hakkı da yenilenir)
        movement.Bounce(launchForce);

        if (animator != null) animator.SetTrigger(HitHash);
        SFX.Play(SoundType.DoubleJump);

        StartCoroutine(HideAndRespawn());
    }

    // ─────────────────────────────────────────────────────────────
    // HideAndRespawn(): Kaybol → bekle → geri gel
    // ─────────────────────────────────────────────────────────────
    private IEnumerator HideAndRespawn()
    {
        arrowCollider.enabled = false;            // Tekrar tetiklenmesin

        yield return new WaitForSeconds(hideDelay);
        spriteRenderer.enabled = false;           // Gizle

        yield return new WaitForSeconds(respawnTime);
        spriteRenderer.enabled = true;            // Geri gel
        arrowCollider.enabled = true;
    }
}