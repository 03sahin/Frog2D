using UnityEngine;

// Fruit: Karakter dokunduğunda toplanan meyve.
// [RequireComponent] = Bu script eklendiğinde objede Collider2D yoksa Unity hata vererek uyarır.
[RequireComponent(typeof(Collider2D))]
public class Fruit : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [SerializeField] private int scoreValue = 100;      // Bu meyve kaç puan veriyor
    [SerializeField] private float destroyDelay = 0.35f; // Toplandıktan kaç saniye sonra yok olsun
                                                         // (Collected animasyonu 6 kare / 20 fps = 0.3 sn, biraz pay bıraktık)

    // Animator'daki "Collected" trigger'ının numarası
    private static readonly int CollectedHash = Animator.StringToHash("Collected");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private Collider2D fruitCollider;
    private bool isCollected; // Toplandı mı? (Aynı meyvenin iki kez sayılmasını önler)

    // ─────────────────────────────────────────────────────────────
    // Awake(): Bileşenleri bul
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        animator = GetComponent<Animator>();
        fruitCollider = GetComponent<Collider2D>();
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerEnter2D(): Bir collider bu meyvenin trigger alanına GİRDİĞİ an Unity bunu otomatik çağırır.
    // "other" = İçeri giren collider (bizim için karakterin Box Collider'ı)
    // ─────────────────────────────────────────────────────────────
    // ─────────────────────────────────────────────────────────────
    // OnTriggerEnter2D(): Karakter meyveye dokunduğunda
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected) return;
        if (!other.CompareTag("Player")) return;

        isCollected = true;
        fruitCollider.enabled = false;

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddFruit(scoreValue);
        }
        else
        {
            Debug.LogWarning("Fruit: Sahnede ScoreManager bulunamadı! GameManager objesine ScoreManager eklendi mi?");
        }

        SFX.Play(SoundType.FruitCollect); // YENİ: Toplama sesi

        if (animator != null)
        {
            animator.SetTrigger(CollectedHash);
        }

        Destroy(gameObject, destroyDelay);
    }
}
