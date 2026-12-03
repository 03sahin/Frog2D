using UnityEngine;

// Checkpoint: Karakter dokunduğunda bayrağı açılan ve yeni yeniden doğma noktası olarak kaydedilen kayıt noktası.
// Her checkpoint yalnızca bir kez etkinleşir.
public class Checkpoint : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [SerializeField] private Transform respawnPoint; // Karakterin doğacağı nokta (Checkpoint'in içindeki RespawnPoint objesi)

    // Animator'daki "Activate" trigger'ının numarası
    private static readonly int ActivateHash = Animator.StringToHash("Activate");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private bool isActivated; // Bu bayrak daha önce açıldı mı?

    // ─────────────────────────────────────────────────────────────
    // Awake(): Bileşenleri bul
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerEnter2D(): Bir collider bu trigger alanına GİRDİĞİ an çağrılır
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isActivated) return;
        if (!other.CompareTag("Player")) return;

        isActivated = true;

        if (animator != null)
        {
            animator.SetTrigger(ActivateHash);
        }

        SFX.Play(SoundType.Checkpoint); // YENİ: Bayrak açılma sesi

        if (RespawnManager.Instance != null)
        {
            Vector3 point = respawnPoint != null ? respawnPoint.position : transform.position;
            RespawnManager.Instance.SetRespawnPoint(point);
        }
        else
        {
            Debug.LogWarning("Checkpoint: Sahnede RespawnManager bulunamadı! GameManager objesine RespawnManager eklendi mi?");
        }
    }
}