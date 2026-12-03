using TMPro;
using UnityEngine;

// FloatingText: Oyun dünyasında beliren, yukarı süzülüp sönen kısa yazı ("+100").
// Önce hafifçe büyüyerek belirir, sonra yükselir ve saydamlaşıp kendini siler.
[RequireComponent(typeof(TextMeshPro))]
public class FloatingText : MonoBehaviour
{
    [SerializeField] private float duration = 0.8f;       // Toplam ömür (saniye)
    [SerializeField] private float riseDistance = 1.2f;   // Ne kadar yükselecek (birim)
    [SerializeField] private float popDuration = 0.12f;   // Belirirken büyüme süresi

    private TextMeshPro textMesh;
    private Vector3 startPosition;
    private Vector3 baseScale;
    private Color baseColor;
    private float timer;

    // ─────────────────────────────────────────────────────────────
    // Init(): Yazıyı, rengini ve boyutunu ayarla
    // ─────────────────────────────────────────────────────────────
    public void Init(string text, Color color, float sizeMultiplier)
    {
        textMesh = GetComponent<TextMeshPro>();
        textMesh.text = text;
        textMesh.color = color;

        baseColor = color;
        startPosition = transform.position;
        baseScale = transform.localScale * sizeMultiplier;
        transform.localScale = Vector3.zero; // Sıfırdan büyüyerek belirsin
        timer = 0f;
    }

    private void Update()
    {
        if (textMesh == null) return;

        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / duration);

        // 1) Yükseliş: başta hızlı, sona doğru yavaşlar (ease-out)
        float rise = 1f - (1f - t) * (1f - t);
        transform.position = startPosition + Vector3.up * (riseDistance * rise);

        // 2) Belirme: 0 → 1.25 → 1 (küçük bir "pıt" efekti)
        if (timer < popDuration)
        {
            float p = timer / popDuration;
            transform.localScale = baseScale * Mathf.Lerp(0f, 1.25f, p);
        }
        else
        {
            float p = Mathf.Clamp01((timer - popDuration) / popDuration);
            transform.localScale = baseScale * Mathf.Lerp(1.25f, 1f, p);
        }

        // 3) Sönme: ömrün son %40'ında saydamlaşır
        float fade = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        textMesh.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * fade);

        if (timer >= duration) Destroy(gameObject);
    }
}