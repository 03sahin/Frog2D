using UnityEngine;

// PlayerVFX: Karakterin ayak tozu efektlerini yönetir.
// - Yerde koşarken: sürekli toz akışı
// - Zıplarken: küçük toz patlaması
// - Hızlı düşüp yere inerken: daha büyük toz patlaması + iniş sesi
// - Toz görseli, karakterin üzerinde durduğu yüzeye göre değişir (buz, çamur, kum)
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerVFX : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Parçacık Sistemi")]
    [SerializeField] private ParticleSystem dustParticles;

    [Header("Koşma Tozu")]
    [SerializeField] private float runDustMinSpeed = 0.5f;

    [Header("Zıplama Tozu")]
    [SerializeField] private float jumpImpulseThreshold = 6f;
    [SerializeField] private int jumpDustCount = 6;

    [Header("İniş Tozu")]
    [SerializeField] private float landSpeedThreshold = 4f;
    [SerializeField] private int landDustCount = 10;

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private PlayerMovement movement;
    private PlayerHealth health;

    private bool wasGrounded;
    private float previousYVelocity;

    private Sprite defaultDustSprite;   // YENİ: Normal zemindeki toz görseli (parçacık sisteminde başta atanmış olan)
    private Sprite currentDustSprite;   // YENİ: Şu an kullanılan toz görseli

    // ─────────────────────────────────────────────────────────────
    // Awake()
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();

        if (dustParticles == null)
        {
            Debug.LogWarning("PlayerVFX: Dust Particles atanmamış! Inspector'dan DustParticles objesini sürükle.");
            return;
        }

        // YENİ: Parçacık sisteminde atanmış olan ilk sprite'ı "varsayılan toz" olarak hatırla
        ParticleSystem.TextureSheetAnimationModule textureSheet = dustParticles.textureSheetAnimation;
        if (textureSheet.spriteCount > 0)
        {
            defaultDustSprite = textureSheet.GetSprite(0);
        }
        currentDustSprite = defaultDustSprite;
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate()
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        if (dustParticles == null) return;

        bool isGrounded = movement.IsGrounded;
        Vector2 velocity = rb.linearVelocity;
        bool isDead = health != null && health.IsDead;

        // YENİ: Yerdeyse, tozun görselini bastığı yüzeye göre ayarla
        if (isGrounded)
        {
            UpdateDustSprite();
        }

        // ── 1) KOŞMA TOZU ──
        ParticleSystem.EmissionModule emission = dustParticles.emission;
        emission.enabled = !isDead && isGrounded && Mathf.Abs(velocity.x) > runDustMinSpeed;

        if (!isDead)
        {
            // ── 2) ZIPLAMA TOZU ──
            if (velocity.y - previousYVelocity > jumpImpulseThreshold)
            {
                dustParticles.Emit(jumpDustCount);
            }

            // ── 3) İNİŞ TOZU ──
            if (isGrounded && !wasGrounded && previousYVelocity < -landSpeedThreshold)
            {
                dustParticles.Emit(landDustCount);
                SFX.Play(SoundType.Land);
            }
        }

        wasGrounded = isGrounded;
        previousYVelocity = velocity.y;
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: UpdateDustSprite(): Yüzeyin toz görseli varsa onu, yoksa varsayılanı kullan
    // ─────────────────────────────────────────────────────────────
    private void UpdateDustSprite()
    {
        GroundSurface surface = movement.CurrentSurface;

        // Yüzeyin özel tozu var mı? Yoksa varsayılan toz.
        Sprite targetSprite = (surface != null && surface.DustSprite != null)
            ? surface.DustSprite
            : defaultDustSprite;

        // Değişmediyse bir şey yapma (her adımda boşuna değiştirmeyelim)
        if (targetSprite == null || targetSprite == currentDustSprite) return;

        // Texture Sheet Animation listesindeki ilk sprite'ı değiştir
        ParticleSystem.TextureSheetAnimationModule textureSheet = dustParticles.textureSheetAnimation;
        if (textureSheet.spriteCount > 0)
        {
            textureSheet.SetSprite(0, targetSprite);
            currentDustSprite = targetSprite;
        }
    }
}