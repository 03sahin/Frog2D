using UnityEngine;

// MovingPlatform: WaypointMover ile hareket eden ve üstündeki karakteri taşıyan platform.
// - Sürekli hareket eder ya da (Start On Touch) üstüne basılınca harekete başlar
// - Hareket ederken "On", dururken "Off" animasyonu
[RequireComponent(typeof(WaypointMover))]
public class MovingPlatform : MonoBehaviour
{
    [SerializeField] private bool startOnTouch = false;     // İşaretliyse karakter basana kadar bekler
    [SerializeField] private float topTolerance = 0.15f;    // "Üstünde duruyor" sayılması için tolerans

    private static readonly int IsMovingHash = Animator.StringToHash("isMoving");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private WaypointMover mover;
    private Collider2D platformCollider;
    private Animator animator;
    private Rigidbody2D rider;   // Üstünde duran karakterin fizik gövdesi (yoksa null)

    private void Awake()
    {
        mover = GetComponent<WaypointMover>();
        platformCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();

        // Basınca başlayacaksa hareketi şimdilik kapat
        if (startOnTouch) mover.enabled = false;
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Üstteki karakteri platformla birlikte taşı
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        if (rider == null || !rider.simulated) return; // Karakter yok veya ölüyor
        if (!mover.enabled) return;

        // Platformun bu adımdaki yer değiştirmesini karaktere de ekle (hem yatay hem dikey)
        rider.position += mover.Velocity * Time.fixedDeltaTime;
    }

    private void Update()
    {
        if (animator == null) return;

        bool isMoving = mover.enabled && mover.Velocity.sqrMagnitude > 0.01f;
        animator.SetBool(IsMovingHash, isMoving);
    }

    // ─────────────────────────────────────────────────────────────
    // Karakter üstünde mi?
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;

        bool onTop = collision.collider.bounds.min.y >= platformCollider.bounds.max.y - topTolerance;
        if (!onTop) return;

        rider = collision.rigidbody;

        // İlk basışta harekete geç
        if (startOnTouch && !mover.enabled)
        {
            mover.enabled = true;
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        // Karakter platformdan ayrıldı (zıpladı veya kenardan düştü)
        if (collision.rigidbody == rider)
        {
            rider = null;
        }
    }
}