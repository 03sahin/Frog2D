using UnityEngine;

// LevelFruitCounter: Bölüm başında sahnedeki toplam meyve sayısını hesaplar.
// Toplam = sahnede duran meyveler + kutulardan çıkacak meyveler.
// HUD ("12 / 44") ve yıldız sistemi ("tüm meyveleri topla") bu sayıyı kullanır.
public class LevelFruitCounter : MonoBehaviour
{
    // Singleton: Diğer scriptler LevelFruitCounter.Instance.TotalFruits diye ulaşabilsin
    public static LevelFruitCounter Instance { get; private set; }

    // Bölümdeki toplam meyve sayısı (sadece bu script değiştirebilir)
    public int TotalFruits { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        CountFruits();
    }

    // ─────────────────────────────────────────────────────────────
    // CountFruits(): Sahnedeki meyveleri ve kutulardaki meyveleri sayar
    // ─────────────────────────────────────────────────────────────
    private void CountFruits()
    {
        // 1) Sahnede duran meyveler
        // FindObjectsInactive.Exclude: Kapalı (gizli) objeleri sayma
        // FindObjectsSortMode.None: Sıralama yapma (daha hızlı)
        Fruit[] fruits = FindObjectsByType<Fruit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int sceneFruits = fruits.Length;

        // 2) Kutulardan çıkacak meyveler
        BreakableBox[] boxes = FindObjectsByType<BreakableBox>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int boxFruits = 0;
        foreach (BreakableBox box in boxes)
        {
            boxFruits += box.FruitCount;
        }

        TotalFruits = sceneFruits + boxFruits;

        Debug.Log($"Bölümdeki toplam meyve: {TotalFruits} (sahnede {sceneFruits}, kutularda {boxFruits})");
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}