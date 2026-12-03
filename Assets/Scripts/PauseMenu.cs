using UnityEngine;
using UnityEngine.InputSystem;        // Pause tuş eşlemesi için
using UnityEngine.SceneManagement;    // Aktif sahnenin adını öğrenmek için

// PauseMenu: Oyunu duraklatır / devam ettirir ve duraklatma menüsü butonlarını yönetir.
// - Esc / gamepad Start veya ekrandaki duraklat butonu → menüyü aç/kapat
// - Menüde: Devam Et, Yeniden Başla, Ana Menü
public class PauseMenu : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [SerializeField] private GameObject pausePanel;          // Duraklatma menüsü paneli
    [SerializeField] private GameObject pauseButton;         // Ekranın köşesindeki duraklat butonu (menü açıkken gizlenir)
    [SerializeField] private string mainMenuScene = "MainMenu";

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private InputAction pauseAction;
    private PlayerMovement playerMovement;
    private PlayerHealth playerHealth;

    private bool isPaused;
    private bool movementWasEnabled; // Duraklatmadan önce hareket scripti açık mıydı? (Devam edince aynı hâline dönsün)

    public bool IsPaused => isPaused;

    // ─────────────────────────────────────────────────────────────
    // Awake(): Tuş eşlemesini bul
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        pauseAction = InputSystem.actions.FindAction("Player/Pause");

        if (pauseAction == null)
        {
            Debug.LogWarning("PauseMenu: 'Player/Pause' eylemi bulunamadı! InputSystem_Actions dosyasına Pause eklendi ve kaydedildi mi?");
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Start(): Karakteri bul, menüyü kapalı başlat
    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        // FindFirstObjectByType: Sahnede bu türde bir bileşen arar ve ilk bulduğunu verir
        playerMovement = FindFirstObjectByType<PlayerMovement>();
        playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (pausePanel != null) pausePanel.SetActive(false); // SetActive(false) = objeyi gizle ve devre dışı bırak
        if (pauseButton != null) pauseButton.SetActive(true);
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Pause tuşunu dinle
    // (Not: timeScale = 0 olsa bile Update çalışmaya devam eder, bu yüzden menüyü kapatabiliriz)
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        if (pauseAction != null && pauseAction.WasPressedThisFrame())
        {
            TogglePause();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // TogglePause(): Duraklatılmışsa devam et, değilse duraklat. (Köşedeki buton da bunu çağırır)
    // ─────────────────────────────────────────────────────────────
    public void TogglePause()
    {
        // Bölüm bittiyse pause açılmasın
        if (LevelManager.Instance != null && LevelManager.Instance.IsComplete) return;
        
        if (isPaused) Resume();
        else Pause();
    }

    // ─────────────────────────────────────────────────────────────
    // Pause(): Oyunu durdur ve menüyü aç
    // ─────────────────────────────────────────────────────────────
    public void Pause()
    {
        if (isPaused) return;

        // Bölüm bittiyse veya karakter ölüm/doğma animasyonundaysa duraklatmaya izin verme
        if (LevelManager.Instance != null && LevelManager.Instance.IsLevelComplete) return;
        if (playerHealth != null && playerHealth.IsDead) return;

        isPaused = true;
        Time.timeScale = 0f; // Zamanı durdur

        if (pausePanel != null) pausePanel.SetActive(true);
        if (pauseButton != null) pauseButton.SetActive(false);

        // Karakterin tuşları okumasını durdur (yoksa duraklatmadayken basılan Space, devam edince zıplatırdı)
        if (playerMovement != null)
        {
            movementWasEnabled = playerMovement.enabled;
            playerMovement.enabled = false;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Resume(): Menüyü kapat ve oyuna devam et (Devam butonu)
    // ─────────────────────────────────────────────────────────────
    public void Resume()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f; // Zamanı normale döndür

        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButton != null) pauseButton.SetActive(true);

        if (playerMovement != null)
        {
            playerMovement.enabled = movementWasEnabled;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // RestartLevel(): Bölümü baştan başlat (Yeniden Başla butonu)
    // ─────────────────────────────────────────────────────────────
    public void RestartLevel()
    {
        // GetActiveScene().name = şu an açık olan sahnenin adı (örn. "Level01")
        LoadScene(SceneManager.GetActiveScene().name);
    }

    // ─────────────────────────────────────────────────────────────
    // GoToMainMenu(): Ana menüye dön (Ana Menü butonu)
    // ─────────────────────────────────────────────────────────────
    public void GoToMainMenu()
    {
        LoadScene(mainMenuScene);
    }

    // ─────────────────────────────────────────────────────────────
    // LoadScene(): Perdeli geçişle sahne yükler
    // ─────────────────────────────────────────────────────────────
    private void LoadScene(string sceneName)
    {
        if (ScreenTransition.Instance != null)
        {
            ScreenTransition.Instance.LoadScene(sceneName); // Bu fonksiyon timeScale'i zaten 1 yapıyor
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // OnDestroy(): Güvenlik önlemi. Sahne kapanırken oyun donuk kalmasın.
    // ─────────────────────────────────────────────────────────────
    private void OnDestroy()
    {
        if (isPaused) Time.timeScale = 1f;
    }
}