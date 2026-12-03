using UnityEngine;

// BreakableBox: Üstten düşülerek veya alttan kafa atılarak vurulan kutu.
// - Her vuruşta içinden bir meyve fırlar (sağa veya sola savrulup yere düşer)
// - Son vuruşta meyve fırlar ve kutu kırılır
// - Üstüne ilk iniş güvenlidir (kutu basamak olarak kullanılabilir)
public class BreakableBox : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Dayanıklılık")]
    [SerializeField] private int maxHits = 1;                 // Kaç vuruşta kırılır (Box1: 1, Box2: 2, Box3: 3)
    [SerializeField] private float hitCooldown = 0.2f;        // İki vuruş arası en kısa süre
    [SerializeField] private float minImpactSpeed = 2f;       // Vuruşun sayılması için gereken en düşük çarpma hızı
    [SerializeField] private float edgeTolerance = 0.15f;     // "Üstten/alttan geldi" toleransı

    [Header("Üstten Basma")]
    [SerializeField] private float playerBounceForce = 10f;   // Üstten vurunca karakterin sekme gücü
    [SerializeField] private bool firstLandingIsSafe = true;  // İlk iniş vuruş sayılmasın (basamak)

    [Header("Meyve")]
    [SerializeField] private GameObject[] fruitPrefabs;       // Her vuruşta bunlardan rastgele biri fırlar
    [SerializeField] private float fruitUpSpeed = 8f;         // Meyvenin yukarı fırlama hızı
    [SerializeField] private float fruitSideSpeed = 5f;       // Meyvenin yana savrulma hızı
    [SerializeField] private float fruitPickupDelay = 0.35f;  // Fırladıktan sonra toplanamaz kalma süresi
    [SerializeField] private float fruitGroundRadius = 0.3f;  // Meyvenin zemine konma collider'ı

    [Header("Kırılma")]
    [SerializeField] private int scoreOnBreak = 50;
    [SerializeField] private float breakShake = 0.2f;
    [SerializeField] private Sprite[] pieceSprites;           // Kırılınca savrulan parçalar
    [SerializeField] private float pieceLaunchSpeed = 6f;
    [SerializeField] private float pieceLifetime = 1.2f;

    private static readonly int HitHash = Animator.StringToHash("Hit");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private Collider2D boxCollider;
    private SpriteRenderer spriteRenderer;

    private int hitsTaken;
    private float lastHitTime = -999f;
    private bool isBroken;
    private bool hasBeenSteppedOn;

    // YENİ: Bu kutu kırılana kadar kaç meyve verecek? (Meyve listesi boşsa 0)
    // LevelFruitCounter bölüm başında bunu okuyup toplam meyveyi hesaplar.
    public int FruitCount => (fruitPrefabs != null && fruitPrefabs.Length > 0) ? maxHits : 0;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        boxCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // ─────────────────────────────────────────────────────────────
    // OnCollisionEnter2D(): Karakter üstten mi düştü, alttan mı vurdu?
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isBroken) return;
        if (!collision.collider.CompareTag("Player")) return;
        if (Time.time < lastHitTime + hitCooldown) return;

        if (Mathf.Abs(collision.relativeVelocity.y) < minImpactSpeed) return;

        Bounds playerBounds = collision.collider.bounds;
        Bounds boxBounds = boxCollider.bounds;

        bool fromAbove = playerBounds.min.y >= boxBounds.max.y - edgeTolerance;
        bool fromBelow = playerBounds.max.y <= boxBounds.min.y + edgeTolerance;

        if (fromAbove)
        {
            // İlk iniş güvenli: sadece sarsıl, vuruş sayma, karakter sekmesin
            if (firstLandingIsSafe && !hasBeenSteppedOn)
            {
                hasBeenSteppedOn = true;
                lastHitTime = Time.time;
                if (animator != null) animator.SetTrigger(HitHash);
                SFX.Play(SoundType.BoxHit);
                return;
            }

            if (collision.rigidbody != null)
            {
                Vector2 velocity = collision.rigidbody.linearVelocity;
                collision.rigidbody.linearVelocity = new Vector2(velocity.x, playerBounceForce);
            }

            TakeHit();
        }
        else if (fromBelow)
        {
            TakeHit();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // TakeHit(): Her vuruşta bir meyve; son vuruşta kırıl
    // ─────────────────────────────────────────────────────────────
    private void TakeHit()
    {
        lastHitTime = Time.time;
        hitsTaken++;

        SpawnFruit();

        if (hitsTaken >= maxHits)
        {
            Break();
            return;
        }

        if (animator != null) animator.SetTrigger(HitHash);
        SFX.Play(SoundType.BoxHit);
    }

    // ─────────────────────────────────────────────────────────────
    // SpawnFruit(): Kutunun tepesinden bir meyve fırlatır (rastgele sağa veya sola)
    // ─────────────────────────────────────────────────────────────
    private void SpawnFruit()
    {
        if (fruitPrefabs == null || fruitPrefabs.Length == 0) return;

        GameObject prefab = fruitPrefabs[Random.Range(0, fruitPrefabs.Length)];
        if (prefab == null) return;

        Bounds boxBounds = boxCollider.bounds;
        Vector2 spawnPosition = new Vector2(boxBounds.center.x, boxBounds.max.y + fruitGroundRadius + 0.05f);

        GameObject fruit = Instantiate(prefab, spawnPosition, Quaternion.identity);

        float side = Random.value > 0.5f ? 1f : -1f;
        PoppedFruit popped = fruit.AddComponent<PoppedFruit>();
        popped.Launch(new Vector2(side * fruitSideSpeed, fruitUpSpeed), fruitPickupDelay, fruitGroundRadius);
    }

    // ─────────────────────────────────────────────────────────────
    // Break(): Puan, sarsıntı, ses, parçalar, yok ol
    // ─────────────────────────────────────────────────────────────
    private void Break()
    {
        isBroken = true;

        if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(scoreOnBreak);
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(breakShake);
        SFX.Play(SoundType.BoxBreak);

        SpawnPieces();
        Destroy(gameObject);
    }

    private void SpawnPieces()
    {
        if (pieceSprites == null) return;

        for (int i = 0; i < pieceSprites.Length; i++)
        {
            if (pieceSprites[i] == null) continue;

            GameObject piece = new GameObject("BoxPiece");
            piece.transform.position = transform.position;

            SpriteRenderer pieceRenderer = piece.AddComponent<SpriteRenderer>();
            pieceRenderer.sprite = pieceSprites[i];
            if (spriteRenderer != null)
            {
                pieceRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                pieceRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
            }

            Rigidbody2D pieceBody = piece.AddComponent<Rigidbody2D>();
            pieceBody.gravityScale = 3f;

            float side = (i % 2 == 0) ? -1f : 1f;
            pieceBody.linearVelocity = new Vector2(
                side * Random.Range(1.5f, 3f),
                Random.Range(pieceLaunchSpeed * 0.6f, pieceLaunchSpeed));
            pieceBody.angularVelocity = Random.Range(-360f, 360f);

            Destroy(piece, pieceLifetime);
        }
    }
}