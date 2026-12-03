using UnityEngine;

// WaypointMover: Objeyi belirlenen noktalar (waypoint) arasında hareket ettirir.
// - PingPong: A → B → C → B → A ... (gidip gelir)
// - Loop:     A → B → C → A → B ... (döngü)
// İsteğe bağlı: noktalarda bekleme, yol boyunca zincir görseli çizme.
// Testere, hareketli platform gibi hareketli tuzaklarda kullanılır.
[RequireComponent(typeof(Rigidbody2D))]
public class WaypointMover : MonoBehaviour
{
    public enum PathMode
    {
        PingPong, // Uçtan uca gidip gel
        Loop      // Son noktadan ilk noktaya dön, döngü yap
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Yol")]
    [SerializeField] private Transform[] waypoints;        // Uğranacak noktalar (çocuk boş objeler). Boşsa obje sabit kalır
    [SerializeField] private PathMode mode = PathMode.PingPong;
    [SerializeField] private float speed = 3f;
    [SerializeField] private float waitAtPoint = 0f;       // Her noktada bekleme süresi

    [Header("Zincir Görseli (isteğe bağlı)")]
    [SerializeField] private Sprite chainSprite;           // Yol boyunca dizilecek zincir halkası görseli
    [SerializeField] private float chainSpacing = 0.5f;    // Halkalar arası mesafe
    [SerializeField] private string chainSortingLayer = "Items";

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private Vector2[] points;     // Waypoint'lerin oyun başındaki dünya konumları (sabit yol)
    private int targetIndex;      // Şu an gidilen noktanın sırası
    private int step = 1;         // PingPong'da ileri (+1) mi geri (-1) mi gidiyoruz
    private float waitTimer;

    // Diğer scriptler (örn. ileride hareketli platform) objenin bu adımdaki hareketini okuyabilsin
    public Vector2 Velocity { get; private set; }

    // ─────────────────────────────────────────────────────────────
    // Awake(): Yolu hafızaya al, zinciri çiz
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic; // Kodla hareket eder, yerçekimi ve itme etkilemez
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        if (waypoints == null || waypoints.Length < 2)
        {
            points = new Vector2[0]; // Yol yok: sabit dur
            return;
        }

        // Noktaların ŞU ANKİ konumlarını kaydet (obje hareket edince çocukları da hareket eder, yol bozulmasın)
        points = new Vector2[waypoints.Length];
        for (int i = 0; i < waypoints.Length; i++)
        {
            points[i] = waypoints[i].position;
        }

        // Objeyi ilk noktaya yerleştir, ikinci noktaya doğru yola çık
        rb.position = points[0];
        transform.position = points[0];
        targetIndex = 1;

        DrawChain();
    }

    // ─────────────────────────────────────────────────────────────
    // FixedUpdate(): Hedef noktaya doğru ilerle
    // ─────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        if (points.Length < 2)
        {
            Velocity = Vector2.zero;
            return;
        }

        // Noktada bekliyorsa
        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            Velocity = Vector2.zero;
            return;
        }

        Vector2 current = rb.position;
        Vector2 target = points[targetIndex];

        // Bu adımda hedefe en fazla "speed × süre" kadar yaklaş
        Vector2 next = Vector2.MoveTowards(current, target, speed * Time.fixedDeltaTime);

        Velocity = (next - current) / Time.fixedDeltaTime;
        rb.MovePosition(next); // Kinematic gövdeyi fizik dostu şekilde taşı

        // Hedefe ulaştıysa bir sonraki noktayı seç
        if (Vector2.Distance(next, target) < 0.001f)
        {
            AdvanceTarget();
            waitTimer = waitAtPoint;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // AdvanceTarget(): Bir sonraki hedef noktayı belirle
    // ─────────────────────────────────────────────────────────────
    private void AdvanceTarget()
    {
        if (mode == PathMode.Loop)
        {
            // Son noktadan sonra başa dön. "%" kalan: (3+1) % 4 = 0
            targetIndex = (targetIndex + 1) % points.Length;
        }
        else
        {
            // Uçlara gelince yön değiştir
            if (targetIndex + step >= points.Length || targetIndex + step < 0)
            {
                step = -step;
            }
            targetIndex += step;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // DrawChain(): Yol boyunca zincir halkalarını yerleştirir (oyun başında bir kez)
    // ─────────────────────────────────────────────────────────────
    private void DrawChain()
    {
        if (chainSprite == null || chainSpacing <= 0f) return;

        // Zincir halkalarını toplayacak ayrı bir obje (tuzakla birlikte hareket ETMESİN diye çocuğu değil)
        GameObject chainRoot = new GameObject(name + "_Chain");

        // Loop modunda son noktadan ilke de bir segment var
        int segmentCount = mode == PathMode.Loop ? points.Length : points.Length - 1;

        for (int i = 0; i < segmentCount; i++)
        {
            Vector2 start = points[i];
            Vector2 end = points[(i + 1) % points.Length];
            float length = Vector2.Distance(start, end);
            int linkCount = Mathf.Max(1, Mathf.FloorToInt(length / chainSpacing));

            for (int j = 0; j <= linkCount; j++)
            {
                // Lerp ile iki nokta arasında eşit aralıklı konum
                Vector2 position = Vector2.Lerp(start, end, (float)j / linkCount);

                GameObject link = new GameObject("ChainLink");
                link.transform.SetParent(chainRoot.transform);
                link.transform.position = position;

                SpriteRenderer linkRenderer = link.AddComponent<SpriteRenderer>();
                linkRenderer.sprite = chainSprite;
                linkRenderer.sortingLayerName = chainSortingLayer;
                linkRenderer.sortingOrder = -1; // Tuzağın arkasında
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Editörde yolu çiz: noktalar (sarı) ve çizgiler (camgöbeği)
    // ─────────────────────────────────────────────────────────────
    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length < 2) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length - 1; i++)
        {
            if (waypoints[i] == null || waypoints[i + 1] == null) continue;
            Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
        }

        if (mode == PathMode.Loop && waypoints[0] != null && waypoints[waypoints.Length - 1] != null)
        {
            Gizmos.DrawLine(waypoints[waypoints.Length - 1].position, waypoints[0].position);
        }

        Gizmos.color = Color.yellow;
        foreach (Transform point in waypoints)
        {
            if (point != null) Gizmos.DrawWireSphere(point.position, 0.2f);
        }
    }
}