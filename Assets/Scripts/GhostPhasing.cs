using System.Collections;
using UnityEngine;

// GhostPhasing: Hayaletin görün-kaybol döngüsü.
// Görünürken: ezilebilir ve temas öldürür. Görünmezken ve geçişlerde: tüm collider'lar kapalı (dokunulamaz).
// Hareket ayrı bir scriptte (EnemyFlyer). Hayalet görünmezken de yolunda ilerlemeye devam eder.
public class GhostPhasing : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Döngü Süreleri")]
    [SerializeField] private float visibleTime = 3f;          // Görünür kalma süresi
    [SerializeField] private float hiddenTime = 2f;           // Görünmez kalma süresi
    [SerializeField] private float disappearDuration = 0.4f;  // Disappear animasyonunun süresi
    [SerializeField] private float appearDuration = 0.4f;     // Appear animasyonunun süresi
    [SerializeField] private bool randomizeStart = true;      // Birden fazla hayalet aynı anda kaybolmasın diye başlangıcı rastgele kaydır

    [Header("Efekt")]
    [SerializeField] private ParticleSystem ghostTrail;       // Görünürken arkasında bıraktığı parçacıklar

    private static readonly int IsVisibleHash = Animator.StringToHash("isVisible");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Collider2D[] colliders;   // Gövde + StompZone

    private bool isTouchable;         // Şu an dokunulabilir mi?
    public bool IsTouchable => isTouchable;

    // ─────────────────────────────────────────────────────────────
    // Awake / OnEnable / OnDisable
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        colliders = GetComponentsInChildren<Collider2D>();
    }

    private void OnEnable()
    {
        StartCoroutine(PhaseLoop());
    }

    private void OnDisable()
    {
        // Script kapanınca (ölümde Enemy kapatır) döngüyü durdur.
        // Collider'lara dokunmuyoruz: ölümde Enemy onları zaten kapatıyor.
        StopAllCoroutines();
        if (spriteRenderer != null) spriteRenderer.enabled = true; // Ölüm animasyonu görünsün
    }

    // ─────────────────────────────────────────────────────────────
    // PhaseLoop(): Sonsuz görün-kaybol döngüsü
    // ─────────────────────────────────────────────────────────────
    private IEnumerator PhaseLoop()
    {
        // Başlangıç: görünür ve dokunulabilir
        SetVisual(true);
        SetTouchable(true);
        SetAnimatorVisible(true);

        // İlk görünürlük süresini rastgele kısalt: sahnedeki hayaletler farklı zamanlarda kaybolsun
        float firstWait = randomizeStart ? Random.Range(0.5f, visibleTime) : visibleTime;
        yield return new WaitForSeconds(firstWait);

        while (true)
        {
            // ── 1) KAYBOLUYOR ──
            SetTouchable(false);              // Animasyon başlarken artık dokunulamaz
            SetAnimatorVisible(false);        // Idle → Disappear
            yield return new WaitForSeconds(disappearDuration);

            // ── 2) GÖRÜNMEZ ──
            SetVisual(false);                 // Tamamen gizle
            yield return new WaitForSeconds(hiddenTime);

            // ── 3) BELİRİYOR ──
            SetVisual(true);
            SetAnimatorVisible(true);         // Hidden → Appear → Idle
            yield return new WaitForSeconds(appearDuration);

            // ── 4) GÖRÜNÜR ──
            SetTouchable(true);               // Animasyon bitti: artık ezilebilir ve tehlikeli
            yield return new WaitForSeconds(visibleTime);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────

    // Tüm collider'ları aç/kapat
    private void SetTouchable(bool touchable)
    {
        isTouchable = touchable;
        foreach (Collider2D col in colliders)
        {
            col.enabled = touchable;
        }
    }

    // Görseli ve parçacık izini aç/kapat
    private void SetVisual(bool visible)
    {
        if (spriteRenderer != null) spriteRenderer.enabled = visible;

        if (ghostTrail != null)
        {
            if (visible) ghostTrail.Play();
            else ghostTrail.Stop();
        }
    }

    private void SetAnimatorVisible(bool visible)
    {
        if (animator != null) animator.SetBool(IsVisibleHash, visible);
    }
}