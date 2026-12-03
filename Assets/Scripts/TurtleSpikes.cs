using System.Collections;
using UnityEngine;

// TurtleSpikes: Dikenlerini sürekli çıkarıp sokan kaplumbağa.
// Dikenler dışarıdayken: tepesi ve yanları tehlikeli (SpikeHitbox açık, StompZone kapalı, temas öldürür)
// Dikenler içerideyken: tepesine basılabilir, yanları zararsız (SpikeHitbox kapalı, StompZone açık, temas öldürmez)
[RequireComponent(typeof(Enemy))]
public class TurtleSpikes : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Tepe Alanları")]
    [SerializeField] private Collider2D stompZone;
    [SerializeField] private Collider2D spikeHitbox;

    [Header("Döngü Süreleri")]
    [SerializeField] private float spikesOutTime = 2.5f;
    [SerializeField] private float spikesInTime = 2f;
    [SerializeField] private float spikesInDuration = 0.35f;
    [SerializeField] private float spikesOutDuration = 0.35f;
    [SerializeField] private bool randomizeStart = true;

    private static readonly int IsSpikyHash = Animator.StringToHash("isSpiky");

    private Animator animator;
    private Enemy enemy;   // YENİ: Temas hasarını açıp kapatmak için

    public bool IsSpiky { get; private set; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        enemy = GetComponent<Enemy>(); // YENİ
    }

    private void OnEnable()
    {
        StartCoroutine(SpikeLoop());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    // ─────────────────────────────────────────────────────────────
    // SpikeLoop(): Sonsuz diken döngüsü
    // ─────────────────────────────────────────────────────────────
    private IEnumerator SpikeLoop()
    {
        SetSpiky(true);

        float firstWait = randomizeStart ? Random.Range(0.5f, spikesOutTime) : spikesOutTime;
        yield return new WaitForSeconds(firstWait);

        while (true)
        {
            // ── 1) DİKENLERİ İÇERİ ÇEK (animasyon bitene kadar hâlâ tehlikeli) ──
            if (animator != null) animator.SetBool(IsSpikyHash, false);
            yield return new WaitForSeconds(spikesInDuration);
            SetSpiky(false);

            // ── 2) GÜVENLİ BEKLEME ──
            yield return new WaitForSeconds(spikesInTime);

            // ── 3) DİKENLERİ DIŞARI ÇIKAR (çıkmaya başladığı an tehlikeli) ──
            SetSpiky(true);
            yield return new WaitForSeconds(spikesOutDuration + spikesOutTime);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // SetSpiky(): Tepe alanlarını, temas hasarını ve animasyonu ayarlar
    // ─────────────────────────────────────────────────────────────
    private void SetSpiky(bool spiky)
    {
        IsSpiky = spiky;

        if (spikeHitbox != null) spikeHitbox.enabled = spiky;
        if (stompZone != null) stompZone.enabled = !spiky;

        // YENİ: Dikenler dışarıdaysa yandan temas öldürür, içerideyse zararsız
        if (enemy != null) enemy.DamagesOnContact = spiky;

        if (animator != null) animator.SetBool(IsSpikyHash, spiky);
    }
}