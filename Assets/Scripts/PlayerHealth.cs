using System.Collections;   // Coroutine'ler için
using UnityEngine;
using Unity.Cinemachine;    // YENİ: Kamerayı ışınlanmadan haberdar etmek için

// PlayerHealth: Karakterin ölümünü ve yeniden doğmasını yönetir.
// Akış: Hit → perde kapanır → ışınlanma (karakter + kamera) → perde açılır → Appearing → kontrol geri gelir
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHealth : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Ölüm ve Doğma Süreleri")]
    [SerializeField] private float hitDuration = 0.6f;    // Hit animasyonu için beklenecek süre
    [SerializeField] private float appearDuration = 0.4f; // Appearing animasyonu için beklenecek süre

    private static readonly int IsDeadHash = Animator.StringToHash("isDead");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private Animator animator;
    private PlayerMovement movement;
    private SpriteRenderer spriteRenderer; // YENİ: Işınlanırken karakteri gizlemek için
    private bool isDead;

    public bool IsDead => isDead;

    // ─────────────────────────────────────────────────────────────
    // Awake(): Bileşenleri bul
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        spriteRenderer = GetComponent<SpriteRenderer>(); // YENİ
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerEnter2D(): "Trap" etiketli bir alana girince öl
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Trap"))
        {
            Die();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Die(): Ölümü başlatır (düşmanlar da çağırır)
    // ─────────────────────────────────────────────────────────────
    public void Die()
    {
        if (isDead) return;
        StartCoroutine(DeathRoutine());
    }

    // ─────────────────────────────────────────────────────────────
    // DeathRoutine(): Ölümden yeniden doğmaya kadar tüm akış
    // ─────────────────────────────────────────────────────────────
    private IEnumerator DeathRoutine()
    {
        // ── 1) ÖLÜM ──
        isDead = true;
        if (movement != null) movement.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        animator.SetBool(IsDeadHash, true);
        SFX.Play(SoundType.Death); // YENİ: Ölüm sesi

        yield return new WaitForSeconds(hitDuration);

        // ── 2) PERDE KAPANIR ──
        ScreenTransition transition = ScreenTransition.Instance;
        if (transition != null)
        {
            yield return StartCoroutine(transition.Close());
        }

        // ── 3) IŞINLANMA (ekran kapalıyken) ──
        if (spriteRenderer != null) spriteRenderer.enabled = false;

        Vector3 oldPosition = transform.position;
        Vector3 respawnPoint = RespawnManager.Instance != null
            ? RespawnManager.Instance.CurrentRespawnPoint
            : transform.position;

        transform.position = respawnPoint;
        rb.position = respawnPoint;

        CinemachineCore.OnTargetObjectWarped(transform, respawnPoint - oldPosition);

        yield return null;

        // ── 4) PERDE AÇILIR ──
        if (transition != null)
        {
            yield return StartCoroutine(transition.Open());
        }

        // ── 5) DOĞMA ──
        if (spriteRenderer != null) spriteRenderer.enabled = true;
        animator.SetBool(IsDeadHash, false);
        SFX.Play(SoundType.Respawn); // YENİ: Doğma sesi

        yield return new WaitForSeconds(appearDuration);

        // ── 6) KONTROLÜ GERİ VER ──
        rb.simulated = true;
        rb.linearVelocity = Vector2.zero;
        if (movement != null) movement.enabled = true;

        isDead = false;
    }
}