using UnityEngine;

// SpikedBall: Sabitleme noktasına zincirle bağlı, sallanan (Swing) veya dönen (Spin) dikenli top.
// Kod sadece ana objeyi döndürür; zincir ve top çocuk oldukları için onunla birlikte hareket eder.
// Değen karakteri öldürür (top "Trap" etiketli bir trigger).
[RequireComponent(typeof(Rigidbody2D))]
public class SpikedBall : MonoBehaviour
{
    public enum MotionMode
    {
        Swing, // Sarkaç gibi sallan
        Spin   // Tam tur dön
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Parçalar")]
    [SerializeField] private Transform ball;               // Dikenli top (çocuk obje)
    [SerializeField] private Sprite chainSprite;           // Zincir halkası görseli

    [Header("Zincir")]
    [SerializeField] private float chainLength = 3f;       // Sabitleme noktası ile top arasındaki mesafe
    [SerializeField] private float linkSpacing = 0.375f;   // Halkalar arası mesafe (1/16'nın katı: piksel düzeni)
    [SerializeField] private string chainSortingLayer = "Items";

    [Header("Hareket")]
    [SerializeField] private MotionMode mode = MotionMode.Swing;
    [SerializeField] private float swingAngle = 60f;       // Sarkaçta merkezden her iki yana en büyük açı (derece)
    [SerializeField] private float swingSpeed = 2f;        // Sarkacın hızı
    [SerializeField] private float spinSpeed = 120f;       // Dönmede saniyedeki derece
    [SerializeField] private bool clockwise = true;        // Dönme yönü
    [SerializeField] private float startOffset = 0f;       // Zaman kaydırma: yan yana toplar farklı anlarda sallansın

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private float spinAngle;   // Dönme modunda o anki açı

    // ─────────────────────────────────────────────────────────────
    // Awake(): Topu yerleştir, zinciri oluştur
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Topu zincirin ucuna, sabitleme noktasının tam altına yerleştir
        if (ball != null)
        {
            ball.localPosition = new Vector3(0f, -chainLength, 0f);
        }

        CreateChain();

        spinAngle = transform.eulerAngles.z;
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Ana objeyi döndür (çocuklar da döner)
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        float angle;

        if (mode == MotionMode.Swing)
        {
            // Sarkaç: açı -swingAngle ile +swingAngle arasında yumuşakça gidip gelir
            angle = swingAngle * Mathf.Sin((Time.time + startOffset) * swingSpeed);
        }
        else
        {
            // Dönme: açı sürekli artar (saat yönünde: azalır, çünkü Unity'de pozitif açı saat yönünün TERSİ)
            float direction = clockwise ? -1f : 1f;
            spinAngle += spinSpeed * direction * Time.fixedDeltaTime;
            angle = spinAngle;
        }

        // Kinematic gövdeyi fizik dostu şekilde döndür
        rb.MoveRotation(angle);
    }

    // ─────────────────────────────────────────────────────────────
    // CreateChain(): Sabitleme noktasından topa kadar zincir halkalarını dizer
    // ─────────────────────────────────────────────────────────────
    private void CreateChain()
    {
        if (chainSprite == null || linkSpacing <= 0f) return;

        int linkCount = Mathf.FloorToInt(chainLength / linkSpacing);

        // i = 0 sabitleme noktasının kendisi. Topun içine halka koymamak için son halkayı atlıyoruz.
        for (int i = 0; i < linkCount; i++)
        {
            GameObject link = new GameObject("ChainLink");
            link.transform.SetParent(transform, false); // false: ebeveynin içinde yerel konumla
            link.transform.localPosition = new Vector3(0f, -i * linkSpacing, 0f);

            SpriteRenderer linkRenderer = link.AddComponent<SpriteRenderer>();
            linkRenderer.sprite = chainSprite;
            linkRenderer.sortingLayerName = chainSortingLayer;
            linkRenderer.sortingOrder = -1; // Topun arkasında
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde zinciri ve hareket alanını çiz
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmos()
    {
        Vector3 pivot = transform.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(pivot, 0.15f); // Sabitleme noktası

        if (mode == MotionMode.Swing && !Application.isPlaying)
        {
            // Sarkacın iki uç konumu
            Vector3 left = Quaternion.Euler(0f, 0f, -swingAngle) * Vector3.down * chainLength;
            Vector3 right = Quaternion.Euler(0f, 0f, swingAngle) * Vector3.down * chainLength;

            Gizmos.color = Color.red;
            Gizmos.DrawLine(pivot, pivot + left);
            Gizmos.DrawLine(pivot, pivot + right);
            Gizmos.DrawLine(pivot, pivot + Vector3.down * chainLength);
        }
        else if (mode == MotionMode.Spin)
        {
            // Dönme dairesi
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(pivot, chainLength);
        }
    }
}