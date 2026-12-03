using System.Collections;
using TMPro;
using UnityEngine;

// WorldMessage: Görünmez bir tetik alanı. Oyuncu girince dünyada bir mesaj belirir ("Dikkatli ol!"),
// bir süre kalır, sonra yükselip söner.
// Prefab olarak sahnenin istenen yerine konur; mesaj, renk ve süre Inspector'dan ayarlanır.
[RequireComponent(typeof(BoxCollider2D))]
public class WorldMessage : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Mesaj")]
    [SerializeField, TextArea(1, 3)] private string message = "Bol şans!"; // TextArea: Inspector'da çok satırlı kutu
    [SerializeField] private Color color = Color.white;
    [SerializeField] private TextMeshPro text;              // Çocuk obje: mesaj yazısı

    [Header("Davranış")]
    [SerializeField] private bool showOnce = true;          // Açıksa bölümde sadece bir kez gösterilir
    [SerializeField] private float holdTime = 2f;           // Tam görünür kalma süresi

    [Header("Animasyon")]
    [SerializeField] private float fadeInTime = 0.25f;      // Belirme süresi
    [SerializeField] private float fadeOutTime = 0.6f;      // Sönme süresi
    [SerializeField] private float riseDistance = 0.4f;     // Sönerken ne kadar yükselsin
    [SerializeField] private float popScale = 1.2f;         // Belirirken ne kadar büyüyüp yerine otursun

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private bool hasShown;
    private Coroutine routine;
    private Vector3 textStartPosition;
    private Vector3 textBaseScale;

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;

        if (text != null)
        {
            text.text = message;
            textStartPosition = text.transform.localPosition;
            textBaseScale = text.transform.localScale;
            SetAlpha(0f); // Oyun başında görünmez
        }
    }

    // OnValidate: Inspector'da bir değer değişince (editörde) çalışır → mesajı anında önizle
    private void OnValidate()
    {
        if (text == null) return;
        text.text = message;
        text.color = color;
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerEnter2D(): Oyuncu alana girdi
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (showOnce && hasShown) return;
        if (text == null) return;

        hasShown = true;

        // Önceki gösterim sürüyorsa baştan başlat
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowRoutine());
    }

    // ─────────────────────────────────────────────────────────────
    // ShowRoutine(): Belir (büyüyerek) → bekle → yükselerek sön
    // ─────────────────────────────────────────────────────────────
    private IEnumerator ShowRoutine()
    {
        text.transform.localPosition = textStartPosition;

        // 1) Belirme: saydamdan opağa, küçükten "popScale"e, sonra normale
        float t = 0f;
        while (t < fadeInTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / fadeInTime);

            SetAlpha(p);
            float scale = p < 0.7f
                ? Mathf.Lerp(0.5f, popScale, p / 0.7f)
                : Mathf.Lerp(popScale, 1f, (p - 0.7f) / 0.3f);
            text.transform.localScale = textBaseScale * scale;

            yield return null;
        }
        SetAlpha(1f);
        text.transform.localScale = textBaseScale;

        // 2) Bekleme
        yield return new WaitForSeconds(holdTime);

        // 3) Sönme: saydamlaşırken yavaşça yükselir
        t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / fadeOutTime);

            SetAlpha(1f - p);
            text.transform.localPosition = textStartPosition + Vector3.up * (riseDistance * p);

            yield return null;
        }

        SetAlpha(0f);
        text.transform.localPosition = textStartPosition;
        routine = null;
    }

    private void SetAlpha(float alpha)
    {
        if (text == null) return;
        Color c = color;
        c.a = color.a * alpha;
        text.color = c;
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde tetik alanını yarı saydam sarı kutu olarak göster (oyunda görünmez)
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmos()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.25f);
        Gizmos.DrawCube(box.offset, box.size);
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(box.offset, box.size);
    }
}