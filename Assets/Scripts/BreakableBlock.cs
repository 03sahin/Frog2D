using UnityEngine;

// BreakableBlock: Alttan kafa atılarak veya yandan kayan kabukla vurularak kırılan blok.
// Kırılınca üst ve alt yarıya ayrılır; her yarı kendi animasyonunu (beyaz parlama → parça) oynatıp düşer.
public class BreakableBlock : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Dayanıklılık")]
    [SerializeField] private int maxHits = 2;
    [SerializeField] private float hitCooldown = 0.2f;
    [SerializeField] private float minImpactSpeed = 2f;
    [SerializeField] private float edgeTolerance = 0.15f;

    [Header("Kırılma")]
    [SerializeField] private int scoreOnBreak = 30;

    [Header("Parçalar")]                                          // DEĞİŞTİ
    [SerializeField] private Sprite[] topPieceFrames;             // YENİ: Üst yarının kareleri (Part 2: _0, _1, _2)
    [SerializeField] private Sprite[] bottomPieceFrames;          // YENİ: Alt yarının kareleri (Part 1: _0, _1, _2)
    [SerializeField] private float pieceFrameRate = 20f;          // YENİ: Parça animasyon hızı (klipler gibi 20)
    [SerializeField] private float topPieceJump = 4f;             // YENİ: Üst yarının yukarı sıçrama hızı
    [SerializeField] private float pieceSideSpeed = 1.2f;         // YENİ: Parçaların yana kayma hızı
    [SerializeField] private float pieceSpin = 90f;               // YENİ: Parçaların dönme hızı (en fazla, derece/sn)
    [SerializeField] private float pieceLifetime = 1.2f;

    private static readonly int HitTopHash = Animator.StringToHash("HitTop");
    private static readonly int HitSideHash = Animator.StringToHash("HitSide");

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Animator animator;
    private Collider2D blockCollider;
    private SpriteRenderer spriteRenderer;

    private int hitsTaken;
    private float lastHitTime = -999f;
    private bool isBroken;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        blockCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // ─────────────────────────────────────────────────────────────
    // OnCollisionEnter2D(): Karakter alttan kafa attı mı?
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isBroken) return;
        if (!collision.collider.CompareTag("Player")) return;

        if (Mathf.Abs(collision.relativeVelocity.y) < minImpactSpeed) return;

        bool fromBelow = collision.collider.bounds.max.y <= blockCollider.bounds.min.y + edgeTolerance;
        if (!fromBelow) return;

        Hit(false);
    }

    // ─────────────────────────────────────────────────────────────
    // Hit(): Bloğa bir vuruş uygular (kayan kabuk da çağırır)
    // ─────────────────────────────────────────────────────────────
    public void Hit(bool fromSide)
    {
        if (isBroken) return;
        if (Time.time < lastHitTime + hitCooldown) return;

        lastHitTime = Time.time;
        hitsTaken++;

        if (hitsTaken >= maxHits)
        {
            Break();
            return;
        }

        if (animator != null) animator.SetTrigger(fromSide ? HitSideHash : HitTopHash);
        SFX.Play(SoundType.BoxHit);
    }

    // ─────────────────────────────────────────────────────────────
    // Break(): Puan, sarsıntı, ses, iki yarı, yok ol
    // ─────────────────────────────────────────────────────────────
    private void Break()
    {
        isBroken = true;

        if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(scoreOnBreak);
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.25f);
        SFX.Play(SoundType.BoxBreak);

        // DEĞİŞTİ: İki yarı. Biri sola biri sağa hafifçe kayar (hangisinin hangi yöne gideceği rastgele)
        float side = Random.value > 0.5f ? 1f : -1f;

        // Üst yarı: önce hafifçe yukarı sıçrar, sonra düşer
        SpawnPiece("BlockTop", topPieceFrames, new Vector2(side * pieceSideSpeed, topPieceJump));

        // Alt yarı: doğrudan düşer
        SpawnPiece("BlockBottom", bottomPieceFrames, new Vector2(-side * pieceSideSpeed, 0f));

        Destroy(gameObject);
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: SpawnPiece(): Bir yarıyı oluşturur, animasyonunu başlatır, savurur
    // ─────────────────────────────────────────────────────────────
    private void SpawnPiece(string pieceName, Sprite[] frames, Vector2 velocity)
    {
        if (frames == null || frames.Length == 0) return;

        // Görseller bloğun tam boyutunda (22x22) ve yarı kendi yerinde çizili.
        // Bu yüzden parçayı bloğun tam merkezine koyunca yarı doğru yerde görünür.
        GameObject piece = new GameObject(pieceName);
        piece.transform.position = transform.position;

        SpriteRenderer pieceRenderer = piece.AddComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            pieceRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            pieceRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
        }

        // Kare animasyonu (beyaz parlama → parça)
        BlockPiece blockPiece = piece.AddComponent<BlockPiece>();
        blockPiece.Init(frames, pieceFrameRate);

        // Fizik: yerçekimiyle düşsün, hafifçe dönsün
        Rigidbody2D pieceBody = piece.AddComponent<Rigidbody2D>();
        pieceBody.gravityScale = 3f;
        pieceBody.linearVelocity = velocity;
        pieceBody.angularVelocity = Random.Range(-pieceSpin, pieceSpin);

        Destroy(piece, pieceLifetime);
    }
}