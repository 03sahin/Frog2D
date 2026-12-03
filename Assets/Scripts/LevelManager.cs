using UnityEngine;
using UnityEngine.SceneManagement;

// LevelManager: Bölümün süresini tutar, bölüm bitince yıldızları hesaplatıp kaydeder ve bölüm sonu ekranını açar.
// Bölüm sonu ekranındaki butonlar (Menü, Tekrar, İleri) buradaki fonksiyonları çağırır.
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Sahneler")]
    [SerializeField] private string nextLevelScene = "";        // Sonraki bölümün sahne adı (boşsa son bölüm)
    [SerializeField] private string menuScene = "MainMenu";     // Ana menü sahnesinin adı

    [Header("Bölüm Sonu")]
    [SerializeField] private LevelCompleteScreen completeScreen; // Bölüm sonu paneli

    // ─────────────────────────────────────────────────────────────
    // DURUM
    // ─────────────────────────────────────────────────────────────
    public float ElapsedTime { get; private set; }  // Bölümde geçen süre (saniye)
    public bool IsComplete { get; private set; }    // Bölüm bitti mi?
    public bool IsLevelComplete => IsComplete;      // Eski ad (diğer scriptler bunu kullanıyor olabilir)

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!IsComplete)
        {
            ElapsedTime += Time.deltaTime;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // CompleteLevel(): Kupa çağırır. Süreyi durdurur, yıldızları hesaplar, kaydeder, ekranı açar.
    // ─────────────────────────────────────────────────────────────
    public void CompleteLevel()
    {
        if (IsComplete) return;
        IsComplete = true;

        // 1) Yıldızları hesapla
        LevelStars stars = LevelStars.Instance != null ? LevelStars.Instance : FindFirstObjectByType<LevelStars>();
        LevelResult result = stars != null ? stars.Evaluate() : null;

        // 2) Sonucu kalıcı olarak kaydet (açılan bölümler, yıldızlar, rekorlar)
        SaveSystem.RecordResult(SceneManager.GetActiveScene().name, result);

        Debug.Log($"BÖLÜM TAMAMLANDI! Süre: {ElapsedTime:F1} sn");

        // 3) Bölüm sonu ekranını aç
        bool hasNextLevel = !string.IsNullOrEmpty(nextLevelScene);

        if (completeScreen != null)
        {
            completeScreen.Show(result, hasNextLevel);
        }
        else
        {
            LoadScene(hasNextLevel ? nextLevelScene : menuScene);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // BUTON FONKSİYONLARI
    // ─────────────────────────────────────────────────────────────
    public void LoadNextLevel()
    {
        LoadScene(string.IsNullOrEmpty(nextLevelScene) ? menuScene : nextLevelScene);
    }

    public void RestartLevel()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMenu()
    {
        // Ana menü açılınca doğrudan bölüm seçim ekranı gelsin
        LevelSelectMenu.OpenOnMenuLoad = true;
        LoadScene(menuScene);
    }

    // ─────────────────────────────────────────────────────────────
    // LoadScene(): Perde geçişiyle sahne yükle (perde yoksa doğrudan)
    // ─────────────────────────────────────────────────────────────
    private void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;

        ScreenTransition transition = FindFirstObjectByType<ScreenTransition>();
        if (transition != null)
        {
            transition.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }
}