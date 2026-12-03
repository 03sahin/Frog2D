using UnityEngine;

// PoppedFruit: Kutudan fırlayan meyveye kodla eklenir.
// Meyveye yerçekimi ve zemine konmasını sağlayan bir collider ekler, onu fırlatır.
// Kısa bir süre toplanamaz (fırladığı görülsün, karakter anında kapmasın).
public class PoppedFruit : MonoBehaviour
{
    private const string PickupLayerName = "Pickup";

    private Collider2D[] pickupTriggers;   // Meyvenin toplama trigger'ları (geçici olarak kapatılacak)
    private float pickupTimer;

    // ─────────────────────────────────────────────────────────────
    // Launch(): Meyveyi fırlat
    // velocity: başlangıç hızı · pickupDelay: toplanamaz kalma süresi · groundRadius: zemine konma collider'ının yarıçapı
    // ─────────────────────────────────────────────────────────────
    public void Launch(Vector2 velocity, float pickupDelay, float groundRadius)
    {
        // 1) Fizik gövdesi: yerçekimiyle düşsün, dönmesin
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.linearVelocity = velocity;

        // 2) Zemine konma collider'ı: Pickup katmanındaki bir çocuk obje (sadece Ground ile çarpışır)
        int pickupLayer = LayerMask.NameToLayer(PickupLayerName);
        if (pickupLayer < 0)
        {
            Debug.LogWarning("PoppedFruit: 'Pickup' katmanı bulunamadı! Tags and Layers'a ekle, " +
                             "yoksa karakter fırlayan meyvelere takılır.");
        }

        GameObject groundColliderObject = new GameObject("GroundCollider");
        groundColliderObject.transform.SetParent(transform, false);
        if (pickupLayer >= 0) groundColliderObject.layer = pickupLayer;

        CircleCollider2D groundCollider = groundColliderObject.AddComponent<CircleCollider2D>();
        groundCollider.radius = groundRadius;

        // 3) Toplama trigger'larını kısa süre kapat
        Collider2D[] allColliders = GetComponents<Collider2D>();
        int triggerCount = 0;
        foreach (Collider2D c in allColliders)
        {
            if (c.isTrigger) triggerCount++;
        }

        pickupTriggers = new Collider2D[triggerCount];
        int index = 0;
        foreach (Collider2D c in allColliders)
        {
            if (!c.isTrigger) continue;
            c.enabled = false;
            pickupTriggers[index++] = c;
        }

        pickupTimer = pickupDelay;
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Süre dolunca toplanabilir yap
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        if (pickupTriggers == null || pickupTimer <= 0f) return;

        pickupTimer -= Time.deltaTime;
        if (pickupTimer <= 0f)
        {
            foreach (Collider2D c in pickupTriggers)
            {
                if (c != null) c.enabled = true;
            }
        }
    }
}