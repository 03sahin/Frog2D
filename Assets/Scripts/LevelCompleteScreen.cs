using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// LevelCompleteScreen: Bölüm sonu ekranı.
// Yıldızları sırayla, parlayarak gösterir; puanı sayarak yükseltir; meyve ve süreyi yazar.
// Tüm animasyonlar "unscaled" zamanla çalışır (oyun dursa bile ekran canlı kalır).
public class LevelCompleteScreen : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Yıldızlar")]
    [SerializeField] private Image[] starImages;          // 3 yıldız Image'ı (soldan sağa)
    [SerializeField] private TMP_Text[] starLabels;       // Yıldızların altındaki açıklamalar (isteğe bağlı)
    [SerializeField] private Sprite starEmpty;
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starShine;

    [Header("Yazılar")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text fruitText;
    [SerializeField] private TMP_Text timeText;

    [Header("Butonlar")]
    [SerializeField] private GameObject nextButton;       // Son bölümde gizlenir

    [Header("Animasyon")]
    [SerializeField] private float fadeDuration = 0.3f;   // Panelin belirme süresi
    [SerializeField] private float starDelay = 0.4f;      // Yıldızlar arası bekleme
    [SerializeField] private float starPopDuration = 0.35f;
    [SerializeField] private float scoreCountDuration = 0.8f;

    [Header("Renkler")]
    [SerializeField] private Color successColor = new Color(1f, 0.79f, 0.24f);   // Altın
    [SerializeField] private Color failColor = new Color(0.94f, 0.36f, 0.36f);   // Kırmızımsı

    private CanvasGroup canvasGroup;

    // ─────────────────────────────────────────────────────────────
    // Show(): Ekranı aç ve sonucu animasyonla göster
    // ─────────────────────────────────────────────────────────────
    public void Show(LevelResult result, bool hasNextLevel)
    {
                // TEŞHİS: Neler geliyor? (Sorun çözülünce bu satırları silebilirsin)
        Debug.Log($"[Bitiş Ekranı] Sonuç: {(result == null ? "YOK ❌" : $"{result.StarCount} yıldız, {result.Score} puan, {result.Fruits}/{result.TotalFruits} meyve")}");
        Debug.Log($"[Bitiş Ekranı] Yıldız Image: {(starImages == null ? 0 : starImages.Length)} | Etiket: {(starLabels == null ? 0 : starLabels.Length)} | " +
                  $"Score: {(scoreText != null ? scoreText.name : "BOŞ")} | Fruit: {(fruitText != null ? fruitText.transform.parent.name + "/" + fruitText.name : "BOŞ")} | " +
                  $"Time: {(timeText != null ? timeText.transform.parent.name + "/" + timeText.name : "BOŞ")} | Full: {(starFull != null ? "var" : "BOŞ")}");
        gameObject.SetActive(true);

        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (nextButton != null) nextButton.SetActive(hasNextLevel);

        // Başlangıç durumu: yıldızlar boş, puan 0
        foreach (Image star in starImages)
        {
            if (star == null) continue;
            star.sprite = starEmpty;
            star.transform.localScale = Vector3.one;
        }

        if (result == null)
        {
            // Yıldız sistemi yoksa sadece paneli aç
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            return;
        }

        FillTexts(result);
        StartCoroutine(ShowRoutine(result));
    }

    // ─────────────────────────────────────────────────────────────
    // FillTexts(): Meyve, süre ve yıldız açıklamaları (puan animasyonla gelecek)
    // ─────────────────────────────────────────────────────────────
    private void FillTexts(LevelResult result)
    {
        if (scoreText != null) scoreText.text = "PUAN  0";

        if (fruitText != null)
        {
            fruitText.text = $"MEYVE  {result.Fruits} / {result.TotalFruits}";
            fruitText.color = result.Stars[1] ? successColor : Color.white;
        }

        if (timeText != null)
        {
            timeText.text = $"SÜRE  {FormatTime(result.Time)}";
            timeText.color = result.Stars[2] ? successColor : failColor;
        }

        // Yıldız açıklamaları: oyuncu neyi kaçırdığını anlasın
        if (starLabels != null && starLabels.Length >= 3)
        {
            if (starLabels[0] != null) starLabels[0].text = "Bitir";
            if (starLabels[1] != null) starLabels[1].text = "Tüm meyve";
            if (starLabels[2] != null) starLabels[2].text = $"≤ {FormatTime(result.TargetTime)}";
        }
    }

    // ─────────────────────────────────────────────────────────────
    // ShowRoutine(): Belirme → yıldızlar sırayla → puan sayımı
    // ─────────────────────────────────────────────────────────────
    private IEnumerator ShowRoutine(LevelResult result)
    {
        // 1) Panel yavaşça belirsin
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                canvasGroup.alpha = t / fadeDuration;
                yield return null;
            }
            canvasGroup.alpha = 1f;
        }

        // 2) Yıldızlar sırayla
        for (int i = 0; i < starImages.Length && i < result.Stars.Length; i++)
        {
            yield return new WaitForSecondsRealtime(starDelay);

            if (result.Stars[i] && starImages[i] != null)
            {
                yield return StartCoroutine(PopStar(starImages[i]));
            }
        }

        // 3) Puan sayarak yükselsin
        yield return StartCoroutine(CountScore(result.Score));
    }

    // ─────────────────────────────────────────────────────────────
    // PopStar(): Yıldız küçükten büyüyüp hafifçe taşar ve yerine oturur, kısa bir parlama yapar
    // ─────────────────────────────────────────────────────────────
    private IEnumerator PopStar(Image star)
    {
        star.sprite = starShine != null ? starShine : starFull;
        SFX.Play(SoundType.FruitCollect);

        float t = 0f;
        while (t < starPopDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / starPopDuration);

            // 0 → 1.3 → 1 : önce büyür, sonra yerine oturur
            float scale = p < 0.6f
                ? Mathf.Lerp(0f, 1.3f, p / 0.6f)
                : Mathf.Lerp(1.3f, 1f, (p - 0.6f) / 0.4f);
            star.transform.localScale = Vector3.one * scale;

            // Parlama karesi animasyonun ilk yarısında görünsün
            if (p > 0.5f) star.sprite = starFull;

            yield return null;
        }

        star.transform.localScale = Vector3.one;
        star.sprite = starFull;
    }

    // ─────────────────────────────────────────────────────────────
    // CountScore(): Puanı 0'dan hedefe doğru sayar
    // ─────────────────────────────────────────────────────────────
    private IEnumerator CountScore(int targetScore)
    {
        if (scoreText == null) yield break;

        float t = 0f;
        while (t < scoreCountDuration)
        {
            t += Time.unscaledDeltaTime;
            int shown = Mathf.RoundToInt(Mathf.Lerp(0, targetScore, t / scoreCountDuration));
            scoreText.text = $"PUAN  {shown}";
            yield return null;
        }

        scoreText.text = $"PUAN  {targetScore}";
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return $"{total / 60:D2}:{total % 60:D2}";
    }
}