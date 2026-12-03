using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// ScreenTransition: Ekranı üstten ve alttan ortaya doğru kapatan / açan perde efekti.
// - Ölüm geçişi için: Close() ve Open() başka coroutine'lerden beklenebilir
// - Sahne geçişi için: LoadScene("SahneAdı") → perde kapanır, yeni sahne yüklenir
// - Sahne açılışında: perde kapalı başlar, kısa bir beklemeden sonra açılır (openOnStart)
public class ScreenTransition : MonoBehaviour
{
    public static ScreenTransition Instance { get; private set; }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Perde Parçaları")]
    [SerializeField] private RectTransform topPanel;
    [SerializeField] private RectTransform bottomPanel;

    [Header("Süreler")]
    [SerializeField] private float closeDuration = 0.35f;
    [SerializeField] private float openDuration = 0.35f;

    [Header("Sahne Açılışı")]
    [SerializeField] private bool openOnStart = true;
    [SerializeField] private float openOnStartDelay = 0.2f; // YENİ: Sahne yüklendikten sonra perde açılmadan önce bekleme (saniye)

    // YENİ: Animasyonun tek bir karede ilerleyebileceği en uzun süre.
    // Takılan (çok uzun süren) karelerde perdenin "atlamasını" önler. 1/30 sn ≈ 0.033
    private const float MaxFrameStep = 1f / 30f;

    private bool isLoadingScene;

    // ─────────────────────────────────────────────────────────────
    // Awake(): Singleton kur, perdenin başlangıç durumunu ayarla
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (topPanel == null || bottomPanel == null)
        {
            Debug.LogWarning("ScreenTransition: Top Panel veya Bottom Panel atanmamış!");
            return;
        }

        SetProgress(openOnStart ? 1f : 0f);
    }

    // ─────────────────────────────────────────────────────────────
    // Start(): Sahne başlarken perdeyi aç
    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        if (openOnStart)
        {
            StartCoroutine(OpenAfterDelay()); // YENİ: Doğrudan açmak yerine önce kısa bekle
        }
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: OpenAfterDelay(): Sahnenin ilk ağır kareleri geçsin diye bekler, sonra perdeyi açar.
    // WaitForSecondsRealtime → oyun duraklatılmış olsa bile gerçek zamanla bekler
    // ─────────────────────────────────────────────────────────────
    private IEnumerator OpenAfterDelay()
    {
        yield return new WaitForSecondsRealtime(openOnStartDelay);
        yield return Open();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ─────────────────────────────────────────────────────────────
    // LoadScene(): Perdeyi kapatıp verilen sahneyi yükler
    // ─────────────────────────────────────────────────────────────
    public void LoadScene(string sceneName)
    {
        if (isLoadingScene) return;
        StartCoroutine(LoadSceneRoutine(sceneName));
    }

    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        isLoadingScene = true;
        Time.timeScale = 1f;

        yield return Close();
        SceneManager.LoadScene(sceneName);
    }

    // ─────────────────────────────────────────────────────────────
    // Close() / Open(): Perdeyi kapat / aç
    // ─────────────────────────────────────────────────────────────
    public IEnumerator Close()
    {
        yield return Animate(0f, 1f, closeDuration);
    }

    public IEnumerator Open()
    {
        yield return Animate(1f, 0f, openDuration);
    }

    // ─────────────────────────────────────────────────────────────
    // Animate(): Perdenin kapalılık oranını yumuşakça değiştirir
    // ─────────────────────────────────────────────────────────────
    private IEnumerator Animate(float from, float to, float duration)
    {
        if (topPanel == null || bottomPanel == null) yield break;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            // YENİ: Mathf.Min ile kare süresini sınırla. Bir kare 0.3 sn sürse bile animasyon en fazla 0.033 sn ilerler.
            elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxFrameStep);

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            SetProgress(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetProgress(to);
    }

    // ─────────────────────────────────────────────────────────────
    // SetProgress(): 0 = tamamen açık, 1 = tamamen kapalı
    // ─────────────────────────────────────────────────────────────
    private void SetProgress(float progress)
    {
        float halfHeight = 0.5f * progress;

        topPanel.anchorMin = new Vector2(0f, 1f - halfHeight);
        topPanel.anchorMax = new Vector2(1f, 1f);
        topPanel.offsetMin = Vector2.zero;
        topPanel.offsetMax = Vector2.zero;

        bottomPanel.anchorMin = new Vector2(0f, 0f);
        bottomPanel.anchorMax = new Vector2(1f, halfHeight);
        bottomPanel.offsetMin = Vector2.zero;
        bottomPanel.offsetMax = Vector2.zero;
    }
}