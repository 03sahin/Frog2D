using UnityEngine;

// Bullet: Düz bir çizgide uçan düşman mermisi.
// - Karaktere çarparsa: parçalanır (karakteri "Trap" etiketi sayesinde PlayerHealth öldürür)
// - Zemine/duvara çarparsa: parçalanır
// - Belirli bir süre sonra kendiliğinden yok olur
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Uçuş")]
    [SerializeField] private float speed = 6f;
    [SerializeField] private float lifetime = 5f;            // En fazla kaç saniye yaşasın
    [SerializeField] private bool spriteFacesLeft = true;     // Mermi görseli varsayılan olarak sola mı bakıyor?

    [Header("Çarpma")]
    [SerializeField] private LayerMask groundLayer;           // Çarpınca parçalanacağı katman (Ground)

    [Header("Parçalanma")]
    [SerializeField] private Sprite[] pieceSprites;           // Bullet Pieces görselleri
    [SerializeField] private float pieceLaunchSpeed = 3f;
    [SerializeField] private float pieceLifetime = 0.8f;

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 direction = Vector2.left;
    private bool isBroken;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        rb.gravityScale = 0f;              // Mermi düz uçar
        Destroy(gameObject, lifetime);     // Ne olursa olsun süre dolunca sil
    }

    // ─────────────────────────────────────────────────────────────
    // Launch(): Mermiyi fırlatan düşman çağırır: "şu yöne uç"
    // ─────────────────────────────────────────────────────────────
    public void Launch(Vector2 newDirection)
    {
        // normalized: Yön vektörünün uzunluğunu 1 yapar (sadece yönü kalır)
        direction = newDirection.normalized;

        // Yatay atışlarda görseli uçuş yönüne çevir
        if (spriteRenderer != null && Mathf.Abs(direction.x) > 0.01f)
        {
            bool movingRight = direction.x > 0f;
            spriteRenderer.flipX = spriteFacesLeft ? movingRight : !movingRight;
        }
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = direction * speed;
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerEnter2D(): Bir şeye çarptığında
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isBroken) return;

        // Karaktere çarptı (ölüm işini PlayerHealth yapıyor, biz sadece parçalanıyoruz)
        if (other.CompareTag("Player"))
        {
            Break();
            return;
        }

        // Zemine/duvara çarptı mı?
        // LayerMask bir "bit maskesi"dir: her katman bir bittir.
        // (1 << katmanNumarası) o katmanın bitini oluşturur. "&" ile maske içinde var mı diye bakarız.
        bool hitGround = (groundLayer.value & (1 << other.gameObject.layer)) != 0;
        if (hitGround)
        {
            Break();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Break(): Parçalara ayrıl ve yok ol (kutu parçalarıyla aynı mantık)
    // ─────────────────────────────────────────────────────────────
    private void Break()
    {
        isBroken = true;

        if (pieceSprites != null)
        {
            for (int i = 0; i < pieceSprites.Length; i++)
            {
                if (pieceSprites[i] == null) continue;

                GameObject piece = new GameObject("BulletPiece");
                piece.transform.position = transform.position;

                SpriteRenderer pieceRenderer = piece.AddComponent<SpriteRenderer>();
                pieceRenderer.sprite = pieceSprites[i];
                if (spriteRenderer != null)
                {
                    pieceRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                    pieceRenderer.sortingOrder = spriteRenderer.sortingOrder;
                }

                Rigidbody2D pieceBody = piece.AddComponent<Rigidbody2D>();
                pieceBody.gravityScale = 2f;

                // Parçalar merminin geldiği yöne doğru geri ve yukarı sıçrasın
                float side = (i % 2 == 0) ? -1f : 1f;
                pieceBody.linearVelocity = new Vector2(
                    -direction.x * pieceLaunchSpeed * 0.5f + side * Random.Range(0.5f, 1.5f),
                    Random.Range(pieceLaunchSpeed * 0.5f, pieceLaunchSpeed));
                pieceBody.angularVelocity = Random.Range(-360f, 360f);

                Destroy(piece, pieceLifetime);
            }
        }

        Destroy(gameObject);
    }
}