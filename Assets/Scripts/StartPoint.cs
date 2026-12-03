using UnityEngine;

// StartPoint: Bölümün başlangıç noktası.
// 1) Oyun başında kendini ilk yeniden doğma noktası olarak kaydeder.
// 2) Karakter alandan ilk kez çıktığında tabelanın "Moving" animasyonunu başlatır.
public class StartPoint : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [SerializeField] private Transform respawnPoint; // Karakterin doğacağı nokta (Start'ın içindeki RespawnPoint objesi)

    // Animator'daki "Moving" trigger'ının numarası
    private static readonly int MovingHash = Animator.StringToHash("Moving");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private bool hasStartedMoving; // Sallanma animasyonu bir kez başladı mı?

    // ─────────────────────────────────────────────────────────────
    // Awake(): Bileşenleri bul
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    // ─────────────────────────────────────────────────────────────
    // Start(): Sahnedeki TÜM objelerin Awake'i bittikten SONRA, ilk karede bir kez çalışır.
    // RespawnManager kendini Awake'te hazırlıyor. Kaydı burada (Start'ta) yaparak
    // yöneticinin kesinlikle hazır olmasını garanti ediyoruz.
    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        if (RespawnManager.Instance == null)
        {
            Debug.LogWarning("StartPoint: Sahnede RespawnManager bulunamadı! GameManager objesine RespawnManager eklendi mi?");
            return;
        }

        // RespawnPoint atandıysa onun konumunu, atanmadıysa Start'ın kendi konumunu kullan.
        // "? :" kısa if-else: (şart) ? (doğruysa bu) : (yanlışsa bu)
        Vector3 point = respawnPoint != null ? respawnPoint.position : transform.position;

        RespawnManager.Instance.SetRespawnPoint(point);
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerExit2D(): Bir collider bu trigger alanından ÇIKTIĞI an Unity bunu otomatik çağırır.
    // (Meyvede kullandığımız OnTriggerEnter2D'nin tersi: "girdi" değil "çıktı")
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerExit2D(Collider2D other)
    {
        // Animasyon zaten başladıysa tekrar tetikleme
        if (hasStartedMoving) return;

        // Çıkan şey karakter değilse ilgilenme
        if (!other.CompareTag("Player")) return;

        hasStartedMoving = true;

        // Tabelanın sallanma animasyonunu başlat
        if (animator != null)
        {
            animator.SetTrigger(MovingHash);
        }
    }
}