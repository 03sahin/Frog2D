using UnityEngine;

// ScorePopups: Puan her arttığında karakterin üstünde uçan bir "+X" yazısı çıkarır.
// Hiçbir scripti değiştirmeden çalışır: ScoreManager'daki puanı her karede izler.
// GameManager objesine eklenir.
public class ScorePopups : MonoBehaviour
{
    [Header("Kalıp")]
    [SerializeField] private FloatingText popupPrefab;

    [Header("Konum")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.3f, 0f);  // Karakterin ne kadar üstünde
    [SerializeField] private float randomSpreadX = 0.35f;                 // Arka arkaya çıkanlar üst üste binmesin

    [Header("Renkler")]
    [SerializeField] private Color scoreColor = new Color(1f, 0.79f, 0.24f);  // Altın: düşman, kutu, blok
    [SerializeField] private Color fruitColor = new Color(1f, 0.6f, 0.25f);   // Turuncu: meyve

    [Header("Büyük Puan")]
    [SerializeField] private int bigScoreThreshold = 300;     // Bu puan ve üstü daha iri yazılsın (kombo vb.)
    [SerializeField] private float bigScoreSize = 1.4f;

    private Transform player;
    private int lastScore;
    private int lastFruits;

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;

        if (ScoreManager.Instance != null)
        {
            lastScore = ScoreManager.Instance.Score;
            lastFruits = ScoreManager.Instance.FruitsCollected;
        }
    }

    // LateUpdate: Diğer tüm scriptler bu karedeki puanı ekledikten SONRA çalışır
    private void LateUpdate()
    {
        if (ScoreManager.Instance == null || popupPrefab == null || player == null) return;

        int score = ScoreManager.Instance.Score;
        int fruits = ScoreManager.Instance.FruitsCollected;

        if (score > lastScore)
        {
            int gained = score - lastScore;
            bool fromFruit = fruits > lastFruits;   // Bu karede meyve de toplandıysa meyve puanıdır
            Spawn(gained, fromFruit);
        }

        lastScore = score;
        lastFruits = fruits;
    }

    // ─────────────────────────────────────────────────────────────
    // Spawn(): Karakterin üstünde bir yazı oluştur
    // ─────────────────────────────────────────────────────────────
    private void Spawn(int amount, bool fromFruit)
    {
        Vector3 position = player.position + offset + Vector3.right * Random.Range(-randomSpreadX, randomSpreadX);

        FloatingText popup = Instantiate(popupPrefab, position, Quaternion.identity);

        Color color = fromFruit ? fruitColor : scoreColor;
        float size = amount >= bigScoreThreshold ? bigScoreSize : 1f;

        popup.Init($"+{amount}", color, size);
    }
}