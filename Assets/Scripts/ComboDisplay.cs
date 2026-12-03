using TMPro;
using UnityEngine;

// ComboDisplay: Kombo olduğunda ekranın üstünde büyük "x2!", "x4!" yazısı patlatır.
// Herhangi bir scriptten ComboDisplay.Show(çarpan) diye çağrılır (static).
// HUD içindeki bir objeye eklenir; obje hep açık kalır, görünürlüğü CanvasGroup ile yönetilir.
[RequireComponent(typeof(CanvasGroup))]
public class ComboDisplay : MonoBehaviour
{
    private static ComboDisplay instance;   // Sahnedeki tek ComboDisplay (static Show() buna ulaşır)

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Yazı")]
    [SerializeField] private TMP_Text comboText;          // "x2!" yazısı

    [Header("Süreler")]
    [SerializeField] private float holdTime = 0.9f;       // Tam görünür kalma süresi
    [SerializeField] private float fadeTime = 0.3f;       // Sönme süresi

    [Header("Patlama")]
    [SerializeField] private float punchScale = 1.7f;     // Belirirken ne kadar büyük başlasın
    [SerializeField] private float punchDuration = 0.15f; // Normal boyuta inme süresi
    [SerializeField] private float tiltAngle = 10f;       // Belirirken en fazla ne kadar yamuk başlasın (derece)
    [SerializeField] private float sizePerTier = 0.15f;   // Her kademede ne kadar büyüsün

    [Header("Kademeler (x2, x4, x8, x16+)")]
    [SerializeField] private Color[] tierColors =
    {
        new Color(1f, 0.85f, 0.3f),   // x2  sarı
        new Color(1f, 0.55f, 0.2f),   // x4  turuncu
        new Color(0.95f, 0.3f, 0.3f), // x8  kırmızı
        new Color(0.75f, 0.4f, 1f)    // x16 mor
    };
    [SerializeField] private float[] tierShake = { 0f, 0.1f, 0.2f, 0.3f }; // Kademe başına ekran sarsıntısı

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private CanvasGroup canvasGroup;
    private Vector3 baseScale;
    private float timer;
    private float targetScale = 1f;
    private float startTilt;
    private bool isShowing;

    private void Awake()
    {
        instance = this;
        canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;           // Başta görünmez
        canvasGroup.blocksRaycasts = false; // Tıklamaları engellemesin
        baseScale = transform.localScale;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ─────────────────────────────────────────────────────────────
    // Show(): Kombo olduğunda çağrılır. 2'den küçük çarpanlarda bir şey göstermez.
    // ─────────────────────────────────────────────────────────────
    public static void Show(int multiplier)
    {
        if (instance == null || multiplier < 2) return;
        instance.Play(multiplier);
    }

    private void Play(int multiplier)
    {
        // Kademe: x2 → 0, x4 → 1, x8 → 2, x16 ve üstü → 3
        int tier = Mathf.FloorToInt(Mathf.Log(multiplier, 2f)) - 1;
        tier = Mathf.Clamp(tier, 0, tierColors.Length - 1);

        if (comboText != null)
        {
            comboText.text = $"x{multiplier}!";
            comboText.color = tierColors[tier];
        }

        targetScale = 1f + tier * sizePerTier;
        startTilt = Random.Range(-tiltAngle, tiltAngle);
        timer = 0f;
        isShowing = true;
        canvasGroup.alpha = 1f;

        // Yüksek kombolarda ekran da sarsılsın
        if (tier < tierShake.Length && tierShake[tier] > 0f && CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(tierShake[tier]);
        }
    }

    private void Update()
    {
        if (!isShowing) return;

        timer += Time.deltaTime;

        // 1) Patlama: büyükten hedef boyuta, yamuktan düze
        float p = Mathf.Clamp01(timer / punchDuration);
        float scale = Mathf.Lerp(punchScale * targetScale, targetScale, p);
        transform.localScale = baseScale * scale;
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startTilt, 0f, p));

        // 2) Bekleme sonrası sönme
        if (timer > holdTime)
        {
            float fade = 1f - (timer - holdTime) / fadeTime;
            canvasGroup.alpha = Mathf.Clamp01(fade);

            if (fade <= 0f) isShowing = false;
        }
    }
}