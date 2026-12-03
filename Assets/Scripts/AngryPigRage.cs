using UnityEngine;

// AngryPigRage: Domuz yaralanınca öfkelenir: kısa süre durur, sonra çok daha hızlı koşar.
// Enemy'nin "Hurt" olayını dinler (abone olur).
[RequireComponent(typeof(Enemy))]
[RequireComponent(typeof(EnemyPatrol))]
public class AngryPigRage : MonoBehaviour
{
    [SerializeField] private float angrySpeed = 4.5f;   // Öfkeliyken koşma hızı
    [SerializeField] private float hurtPause = 0.5f;    // Yaralanınca kaç saniye dursun (Hit1 animasyonu için)

    private static readonly int IsAngryHash = Animator.StringToHash("isAngry");

    private Enemy enemy;
    private EnemyPatrol patrol;
    private Animator animator;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        patrol = GetComponent<EnemyPatrol>();
        animator = GetComponent<Animator>();
    }

    // Script açılınca yayına abone ol, kapanınca aboneliği bırak.
    // (Abonelik bırakılmazsa silinmiş objeye yayın gitmeye çalışır ve hata çıkar.)
    private void OnEnable()
    {
        enemy.Hurt += OnHurt;
    }

    private void OnDisable()
    {
        enemy.Hurt -= OnHurt;
    }

    // ─────────────────────────────────────────────────────────────
    // OnHurt(): Enemy "yaralandım" yayını yaptığında çağrılır
    // ─────────────────────────────────────────────────────────────
    private void OnHurt(int hitsRemaining)
    {
        patrol.PauseFor(hurtPause);      // Hit1 animasyonu oynarken dursun
        patrol.MoveSpeed = angrySpeed;   // Sonra öfkeyle koşsun

        if (animator != null)
        {
            animator.SetBool(IsAngryHash, true); // Walk yerine Run animasyonu
        }
    }
}