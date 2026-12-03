using UnityEngine;

// StompZone: Düşmanın başının üstündeki ince trigger alanı.
// Karakter bu alana yukarıdan DÜŞEREK girerse (veya içindeyken düşmeye başlarsa) düşman ezilir.
// Bu script düşmanın ÇOCUK objesinde durur ve ezilme bilgisini ana objedeki Enemy scriptine iletir.
public class StompZone : MonoBehaviour
{
    [SerializeField] private float maxUpwardSpeed = 0.1f; // Karakter bundan hızlı YÜKSELİYORSA ezme sayılmaz

    private Enemy enemy;

    private void Awake()
    {
        // GetComponentInParent: Bu objede veya üst objelerinde Enemy scriptini arar
        enemy = GetComponentInParent<Enemy>();

        if (enemy == null)
        {
            Debug.LogWarning("StompZone: Üst objede Enemy scripti bulunamadı!");
        }
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerStay2D(): Bir collider bu alanın İÇİNDE KALDIĞI sürece her fizik adımında çağrılır.
    // Enter yerine Stay kullanıyoruz: Karakter alana yükselirken girip sonra düşmeye başlarsa da ezme yakalanır.
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerStay2D(Collider2D other)
    {
        if (enemy == null || enemy.IsDead) return;
        if (!other.CompareTag("Player")) return;

        // attachedRigidbody: Bu collider'ın bağlı olduğu fizik gövdesi (karakterin Rigidbody2D'si)
        Rigidbody2D playerBody = other.attachedRigidbody;
        if (playerBody == null) return;

        // Karakter yükseliyorsa ezme değil (örneğin düşmanın yanından zıplayıp geçerken)
        if (playerBody.linearVelocity.y > maxUpwardSpeed) return;

        // Karakter ölüyse/doğuyorsa ezme sayma
        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;

        enemy.OnStomped(other.gameObject);
    }
}