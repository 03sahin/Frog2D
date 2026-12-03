using UnityEngine;

// FanTrap: Yukarı doğru rüzgâr üfleyen vantilatör.
// Rüzgâr alanındaki karakterin dikey hızını yavaşça yukarı çeker: karakter yükselir, alanın tepesinde süzülür.
// Sürekli çalışabilir veya belirli aralıklarla açılıp kapanabilir.
public class FanTrap : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Rüzgâr Alanı")]
    [SerializeField] private Vector2 windSize = new Vector2(1.5f, 5f);   // Rüzgâr alanının genişliği ve yüksekliği
    [SerializeField] private Vector2 windOffset = new Vector2(0f, 2.75f); // Alanın vantilatöre göre konumu (yukarıda)
    [SerializeField] private LayerMask playerLayer;                      // Karakterin katmanı (Player)

    [Header("Rüzgâr Gücü")]
    [SerializeField] private float liftSpeed = 8f;           // Rüzgârın karakteri taşıyacağı en yüksek yukarı hız
    [SerializeField] private float liftAcceleration = 40f;   // Karakterin bu hıza ne kadar çabuk ulaşacağı

    [Header("Zamanlama")]
    [SerializeField] private bool alwaysOn = true;           // İşaretliyse hep çalışır
    [SerializeField] private float onTime = 3f;              // Zamanlı modda açık kalma süresi
    [SerializeField] private float offTime = 2f;             // Zamanlı modda kapalı kalma süresi
    [SerializeField] private bool randomizeStart = true;

    [Header("Efekt")]
    [SerializeField] private ParticleSystem windParticles;   // Rüzgâr parçacıkları (çocuk obje)

    private static readonly int IsOnHash = Animator.StringToHash("isOn");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private bool isOn;
    private float timer;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        if (alwaysOn)
        {
            SetOn(true);
        }
        else
        {
            // Zamanlı modda rastgele bir noktadan başla
            bool startOn = !randomizeStart || Random.value > 0.5f;
            SetOn(startOn);
            float duration = startOn ? onTime : offTime;
            timer = randomizeStart ? Random.Range(0f, duration) : duration;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Zamanlı modda aç/kapa
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        if (alwaysOn) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            SetOn(!isOn);                      // Durumu tersine çevir
            timer = isOn ? onTime : offTime;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Rüzgâr alanındaki karakteri yukarı it
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        if (!isOn) return;

        Vector2 center = (Vector2)transform.position + windOffset;

        // Rüzgâr alanında karakter var mı?
        Collider2D hit = Physics2D.OverlapBox(center, windSize, 0f, playerLayer);
        if (hit == null) return;

        Rigidbody2D body = hit.attachedRigidbody;
        if (body == null || !body.simulated) return; // Karakter ölüyorsa (fizik kapalı) dokunma

        // Dikey hızı yavaşça "liftSpeed"e doğru taşı. Yatay hıza dokunma: oyuncu sağa sola hareket edebilsin.
        float newVerticalSpeed = Mathf.MoveTowards(body.linearVelocity.y, liftSpeed, liftAcceleration * Time.fixedDeltaTime);
        body.linearVelocity = new Vector2(body.linearVelocity.x, newVerticalSpeed);
    }

    // ─────────────────────────────────────────────────────────────
    // SetOn(): Vantilatörü aç/kapat (animasyon ve parçacıklar)
    // ─────────────────────────────────────────────────────────────
    private void SetOn(bool on)
    {
        isOn = on;

        if (animator != null) animator.SetBool(IsOnHash, on);

        if (windParticles != null)
        {
            if (on) windParticles.Play();
            else windParticles.Stop();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde rüzgâr alanını çiz (açık mavi kutu)
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 0.8f, 1f);
        Gizmos.DrawWireCube((Vector2)transform.position + windOffset, windSize);
    }
}