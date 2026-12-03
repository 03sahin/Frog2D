using UnityEngine;

// LevelResult: Bir bölümün sonucu. Bölüm sonu ekranı ve kayıt sistemi bu bilgiyi kullanacak.
// [System.Serializable]: Inspector'da ve kayıt sisteminde kullanılabilsin
[System.Serializable]
public class LevelResult
{
    public int Score;          // Toplam puan
    public int Fruits;         // Toplanan meyve
    public int TotalFruits;    // Bölümdeki toplam meyve
    public float Time;         // Bitirme süresi (saniye)
    public float TargetTime;   // Hedef süre (saniye)
    public bool[] Stars;       // [0] bitirdi, [1] tüm meyveler, [2] süre hedefi
    public int StarCount;      // Kazanılan yıldız sayısı (0-3)
}

// LevelStars: Bölüm bitince 3 yıldızı hesaplar.
// GameManager objesine eklenir. Hedef süre her bölümde Inspector'dan ayarlanır.
public class LevelStars : MonoBehaviour
{
    public static LevelStars Instance { get; private set; }

    [Header("Hedef")]
    [SerializeField] private float targetTime = 60f;   // 3. yıldız için en geç bitirme süresi (saniye)

    public float TargetTime => targetTime;

    // Son hesaplanan sonuç (bölüm bitmeden null)
    public LevelResult LastResult { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ─────────────────────────────────────────────────────────────
    // Evaluate(): Bölüm bittiği an çağrılır, sonucu hesaplar ve saklar.
    // İki kez çağrılırsa ilk sonucu döndürür (yıldızlar sonradan değişmesin).
    // ─────────────────────────────────────────────────────────────
    public LevelResult Evaluate()
    {
        if (LastResult != null) return LastResult;

        LevelManager levelManager = FindFirstObjectByType<LevelManager>();
        float time = levelManager != null ? levelManager.ElapsedTime : 0f;

        int score = ScoreManager.Instance != null ? ScoreManager.Instance.Score : 0;
        int fruits = ScoreManager.Instance != null ? ScoreManager.Instance.FruitsCollected : 0;
        int totalFruits = LevelFruitCounter.Instance != null ? LevelFruitCounter.Instance.TotalFruits : 0;

        bool[] stars = new bool[3];
        stars[0] = true;                                       // Bitirdi
        stars[1] = fruits >= totalFruits;                      // Tüm meyveler (bölümde meyve yoksa otomatik kazanılır)
        stars[2] = time <= targetTime;                         // Süre hedefi

        int starCount = 0;
        foreach (bool star in stars)
        {
            if (star) starCount++;
        }

        LastResult = new LevelResult
        {
            Score = score,
            Fruits = fruits,
            TotalFruits = totalFruits,
            Time = time,
            TargetTime = targetTime,
            Stars = stars,
            StarCount = starCount
        };

        Debug.Log($"⭐ YILDIZ: {starCount}/3 | Bitirdi ✓ | Meyve {fruits}/{totalFruits} {(stars[1] ? "✓" : "✗")} | " +
                  $"Süre {time:F1} sn / hedef {targetTime:F0} sn {(stars[2] ? "✓" : "✗")}");

        return LastResult;
    }
}