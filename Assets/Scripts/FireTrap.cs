using UnityEngine;

// FireTrap: Üstünde durulabilen, alevlenen blok.
// - TriggerOnStep: Karakter üstüne basınca → uyarı (kıvılcım) → yanma → soğuma → sönük
// - Timed: Kendi kendine belirli aralıklarla yanıp söner
// Yanarken üstteki alev alanı (FlameHitbox, Trap etiketli) karakteri öldürür.
public class FireTrap : MonoBehaviour
{
    public enum FireMode
    {
        TriggerOnStep, // Basınca tetiklenir
        Timed          // Zamanlı döngü
    }

    private enum FireState
    {
        Off,      // Sönük
        Warning,  // Kıvılcım (uyarı)
        Burning,  // Yanıyor
        Cooldown  // Soğuyor
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Mod")]
    [SerializeField] private FireMode mode = FireMode.TriggerOnStep;

    [Header("Alev Alanı")]
    [SerializeField] private Collider2D flameHitbox;       // Alevin olduğu alan (FlameHitbox çocuğu)

    [Header("Süreler")]
    [SerializeField] private float warningTime = 0.6f;     // Kıvılcım süresi (kaçma şansı)
    [SerializeField] private float burnTime = 1.5f;        // Yanma süresi
    [SerializeField] private float cooldownTime = 0.5f;    // Söndükten sonra tekrar tetiklenmeme süresi

    [Header("Zamanlı Mod")]
    [SerializeField] private float timedOffTime = 2f;      // Zamanlı modda sönük kalma süresi
    [SerializeField] private bool randomizeStart = true;   // Yan yana zamanlı ateşler aynı anda yanmasın

    [Header("Algılama")]
    [SerializeField] private float topTolerance = 0.15f;   // "Üstünde duruyor" sayılması için tolerans

    private static readonly int StateHash = Animator.StringToHash("State");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private Collider2D blockCollider;   // Bloğun kendi katı collider'ı
    private FireState state = FireState.Off;
    private float timer;

    // ─────────────────────────────────────────────────────────────
    // Awake()
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        animator = GetComponent<Animator>();
        blockCollider = GetComponent<Collider2D>();

        if (flameHitbox != null) flameHitbox.enabled = false;

        if (mode == FireMode.Timed)
        {
            timer = randomizeStart ? Random.Range(0f, timedOffTime) : timedOffTime;
        }

        SetAnimState(0);
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Durum makinesi
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        switch (state)
        {
            case FireState.Off:
                // Zamanlı modda süre dolunca kendiliğinden tetiklen
                if (mode == FireMode.Timed)
                {
                    timer -= Time.deltaTime;
                    if (timer <= 0f) StartWarning();
                }
                // Basınca modunda tetiklenmeyi OnCollisionStay2D yapıyor
                break;

            case FireState.Warning:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    // 🔥 Alev!
                    state = FireState.Burning;
                    timer = burnTime;
                    if (flameHitbox != null) flameHitbox.enabled = true;
                    SetAnimState(2);
                }
                break;

            case FireState.Burning:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    // Sön
                    state = FireState.Cooldown;
                    timer = cooldownTime;
                    if (flameHitbox != null) flameHitbox.enabled = false;
                    SetAnimState(0);
                }
                break;

            case FireState.Cooldown:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    state = FireState.Off;
                    timer = timedOffTime; // Zamanlı mod için bir sonraki bekleme
                }
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // OnCollisionStay2D(): Karakter bloğun üstünde duruyorsa ve ateş sönükse tetikle
    // (Stay kullanıyoruz: Karakter soğuma süresinde üstünde kalırsa, ateş sönük olunca yine tetiklensin)
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (mode != FireMode.TriggerOnStep) return;
        if (state != FireState.Off) return;
        if (!collision.collider.CompareTag("Player")) return;

        // Karakter bloğun ÜSTÜNDE mi? (Yandan dokunmak tetiklemesin)
        bool onTop = collision.collider.bounds.min.y >= blockCollider.bounds.max.y - topTolerance;
        if (onTop) StartWarning();
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────
    private void StartWarning()
    {
        state = FireState.Warning;
        timer = warningTime;
        SetAnimState(1);
    }

    private void SetAnimState(int value)
    {
        if (animator != null) animator.SetInteger(StateHash, value);
    }
}