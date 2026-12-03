using UnityEngine;

// ScoreManager: Oyunun puanını ve toplanan meyve sayısını tutan tekil (singleton) yönetici.
// Sahnede sadece BİR tane bulunur. Meyveler, düşmanlar ve kutular puan eklemek için buna başvurur.
// Ekrandaki göstergeyi (HUD) HUDController, buradaki değerleri okuyarak günceller.
public class ScoreManager : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // SINGLETON
    // ─────────────────────────────────────────────────────────────
    public static ScoreManager Instance { get; private set; }

    // ─────────────────────────────────────────────────────────────
    // VERİLER (dışarıdan okunabilir, sadece bu sınıf değiştirebilir)
    // ─────────────────────────────────────────────────────────────
    public int Score { get; private set; }            // Toplam puan
    public int FruitsCollected { get; private set; }  // Toplanan meyve sayısı

    // ─────────────────────────────────────────────────────────────
    // Awake(): Oyun başında bir kez çalışır
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        // Tek yönetici kuralı
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    // ─────────────────────────────────────────────────────────────
    // AddFruit(): Bir meyve toplandığında çağrılır (Fruit.cs)
    // ─────────────────────────────────────────────────────────────
    public void AddFruit(int points)
    {
        FruitsCollected++;   // Meyve sayacını 1 artır
        AddScore(points);    // Puanı ekle
    }

    // ─────────────────────────────────────────────────────────────
    // AddScore(): Puan ekler (Fruit, Enemy ve BreakableBox kullanır)
    // ─────────────────────────────────────────────────────────────
    public void AddScore(int points)
    {
        Score += points;     // "+=" → Score = Score + points
    }
}