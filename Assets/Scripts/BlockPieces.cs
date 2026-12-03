using UnityEngine;

// BlockPiece: Kırılan bloğun bir parçası.
// Verilen kareleri sırayla oynatır (beyaz parlama → parça) ve son karede kalır.
// BreakableBlock bu bileşeni kodla ekleyip Init() ile başlatır.
public class BlockPiece : MonoBehaviour
{
    private Sprite[] frames;              // Oynatılacak kareler
    private float frameDuration;          // Bir karenin ekranda kalma süresi (saniye)
    private SpriteRenderer spriteRenderer;

    private int frameIndex;
    private float frameTimer;

    // ─────────────────────────────────────────────────────────────
    // Init(): Parçayı başlat. frameRate: saniyedeki kare sayısı (klipler gibi 20)
    // ─────────────────────────────────────────────────────────────
    public void Init(Sprite[] animationFrames, float frameRate)
    {
        frames = animationFrames;
        frameDuration = 1f / Mathf.Max(1f, frameRate);
        spriteRenderer = GetComponent<SpriteRenderer>();

        frameIndex = 0;
        frameTimer = 0f;

        if (frames != null && frames.Length > 0 && spriteRenderer != null)
        {
            spriteRenderer.sprite = frames[0];
        }
    }

    private void Update()
    {
        if (frames == null || spriteRenderer == null) return;

        // Son kareye geldiysek orada kal
        if (frameIndex >= frames.Length - 1) return;

        frameTimer += Time.deltaTime;
        if (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;
            spriteRenderer.sprite = frames[frameIndex];
        }
    }
}