using UnityEngine;

// Trampoline: Üstüne düşen veya basan karakteri yükseğe fırlatır.
// Karakterin çift zıplama hakkı da yenilenir (PlayerMovement.Bounce sayesinde).
public class Trampoline : MonoBehaviour
{
    [SerializeField] private float bounceForce = 20f;     // Fırlatma gücü (normal zıplama 14)
    [SerializeField] private float topTolerance = 0.2f;   // "Üstten geldi" sayılması için tolerans
    [SerializeField] private float cooldown = 0.15f;      // Arka arkaya iki kez tetiklenmesin

    private static readonly int JumpHash = Animator.StringToHash("Jump");

    private Collider2D trampolineCollider;
    private Animator animator;
    private float lastBounceTime = -999f;

    private void Awake()
    {
        trampolineCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
    }

    // Enter: Üstüne düşünce. Stay: Üstünde bir şekilde durursa da fırlatsın.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryBounce(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryBounce(collision);
    }

    private void TryBounce(Collision2D collision)
    {
        if (Time.time < lastBounceTime + cooldown) return;
        if (!collision.collider.CompareTag("Player")) return;

        // Sadece üstten temas fırlatır (yandan çarpmak değil)
        bool fromAbove = collision.collider.bounds.min.y >= trampolineCollider.bounds.max.y - topTolerance;
        if (!fromAbove) return;

        PlayerMovement movement = collision.collider.GetComponent<PlayerMovement>();
        if (movement == null) return;

        movement.Bounce(bounceForce);
        lastBounceTime = Time.time;

        if (animator != null) animator.SetTrigger(JumpHash);
        SFX.Play(SoundType.Jump);
    }
}