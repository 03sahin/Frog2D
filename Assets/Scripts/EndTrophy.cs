using System.Collections;
using UnityEngine;

// EndTrophy: Bölüm sonu kupası.
// Karakter dokunduğunda: kontrolleri kilitler → kupa basılır + konfeti + sarsıntı → karakter kaybolur → bölüm tamamlanır.
public class EndTrophy : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [SerializeField] private ParticleSystem confetti;        // Kupanın içindeki Confetti objesi
    [SerializeField] private float disappearDelay = 0.6f;    // Kupa basıldıktan kaç saniye sonra karakter kaybolmaya başlasın
    [SerializeField] private float disappearDuration = 0.4f; // Disappearing animasyonunun süresi (7 kare / 20 fps ≈ 0.35 sn)

    private static readonly int PressedHash = Animator.StringToHash("Pressed");     // Kupanın Animator'ında
    private static readonly int DisappearHash = Animator.StringToHash("Disappear"); // Karakterin Animator'ında
    private static readonly int SpeedHash = Animator.StringToHash("Speed");         // Karakterin Animator'ında

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private bool isUsed; // Kupaya zaten dokunuldu mu?

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerEnter2D(): Karakter kupaya dokunduğunda
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isUsed) return;
        if (!other.CompareTag("Player")) return;

        // Ölü karakter kupayı tetikleyemesin
        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;

        isUsed = true;
        StartCoroutine(FinishRoutine(other.gameObject));
    }

    // ─────────────────────────────────────────────────────────────
    // FinishRoutine(): Bölüm sonu gösterisi
    // ─────────────────────────────────────────────────────────────
    private IEnumerator FinishRoutine(GameObject player)
    {
        // ── 1) Karakteri kilitle ──
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;

        Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.simulated = false;
        }

        Animator playerAnimator = player.GetComponent<Animator>();
        if (playerAnimator != null)
        {
            playerAnimator.SetFloat(SpeedHash, 0f);
        }

        // ── 2) Kutlama: kupa basılır + konfeti + sarsıntı + ses ──
        if (animator != null) animator.SetTrigger(PressedHash);
        if (confetti != null) confetti.Play();
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.3f);
        SFX.Play(SoundType.LevelComplete); // YENİ: Zafer sesi

        yield return new WaitForSeconds(disappearDelay);

        // ── 3) Karakter kaybolur ──
        if (playerAnimator != null) playerAnimator.SetTrigger(DisappearHash);

        yield return new WaitForSeconds(disappearDuration);

        SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
        if (playerRenderer != null) playerRenderer.enabled = false;

        // ── 4) Bölüm tamamlandı ──
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.CompleteLevel();
        }
        else
        {
            Debug.LogWarning("EndTrophy: Sahnede LevelManager bulunamadı! GameManager objesine LevelManager eklendi mi?");
        }
    }
}