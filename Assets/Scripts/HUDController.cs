using TMPro;
using UnityEngine;

// HUDController: Ekranın sağ üstündeki puan, meyve ve süre yazılarını günceller.
// - Tüm meyveler toplanınca meyve yazısı altın sarısı olur
// - Hedef süre geçilince süre yazısı kırmızı olur (3. yıldız kaçtı)
public class HUDController : MonoBehaviour
{
    [Header("Yazılar")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text fruitText;
    [SerializeField] private TMP_Text timeText;

    [Header("Renkler")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color completeColor = new Color(1f, 0.79f, 0.24f);   // Altın sarısı
    [SerializeField] private Color overTimeColor = new Color(0.94f, 0.36f, 0.36f); // YENİ: Kırmızımsı

    private int lastScore = -1;
    private int lastFruits = -1;
    private int lastTotalFruits = -1;
    private int lastSeconds = -1;

    private LevelManager levelManager;

    private void Start()
    {
        levelManager = FindFirstObjectByType<LevelManager>();
    }

    private void Update()
    {
        UpdateScore();
        UpdateFruits();
        UpdateTime();
    }

    private void UpdateScore()
    {
        if (scoreText == null || ScoreManager.Instance == null) return;

        int score = ScoreManager.Instance.Score;
        if (score == lastScore) return;

        lastScore = score;
        scoreText.text = $"PUAN  {score}";
    }

    private void UpdateFruits()
    {
        if (fruitText == null || ScoreManager.Instance == null) return;

        int collected = ScoreManager.Instance.FruitsCollected;
        int total = LevelFruitCounter.Instance != null ? LevelFruitCounter.Instance.TotalFruits : 0;

        if (collected == lastFruits && total == lastTotalFruits) return;

        lastFruits = collected;
        lastTotalFruits = total;

        fruitText.text = total > 0 ? $"MEYVE  {collected} / {total}" : $"MEYVE  {collected}";

        bool allCollected = total > 0 && collected >= total;
        fruitText.color = allCollected ? completeColor : normalColor;
    }

    private void UpdateTime()
    {
        if (timeText == null || levelManager == null) return;

        int seconds = Mathf.FloorToInt(levelManager.ElapsedTime);
        if (seconds == lastSeconds) return;

        lastSeconds = seconds;
        int minutes = seconds / 60;
        int remaining = seconds % 60;
        timeText.text = $"SÜRE  {minutes:D2}:{remaining:D2}";

        // YENİ: Hedef süre geçildiyse kırmızı
        bool overTime = LevelStars.Instance != null && levelManager.ElapsedTime > LevelStars.Instance.TargetTime;
        timeText.color = overTime ? overTimeColor : normalColor;
    }
}