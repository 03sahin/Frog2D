using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// LevelSelectMenu: Bölüm seçim ekranı.
// Bölüm butonlarını kodla üretir; kilit ve yıldızları kayıt sisteminden okur.
// Bir bölümden "Menü" ile dönülünce otomatik açılır.
public class LevelSelectMenu : MonoBehaviour
{
    // Bölümden ana menüye dönülürken true yapılır → ana menü açılınca bölüm seçim ekranı doğrudan açılır
    public static bool OpenOnMenuLoad;

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Panel")]
    [SerializeField] private GameObject panel;                // LevelSelectPanel (açılıp kapanan obje)

    [Header("Butonlar")]
    [SerializeField] private LevelButton buttonPrefab;        // Tek bölüm butonu kalıbı
    [SerializeField] private Transform grid;                  // Butonların dizileceği obje (Grid Layout Group)
    [SerializeField] private Sprite[] numberSprites;          // 01..50 numara görselleri (sırayla)

    [Header("Bölümler")]
    [SerializeField] private int levelCount = 50;             // Toplam bölüm sayısı
    [SerializeField] private string sceneNameFormat = "Level{0:D2}"; // Sahne adı kalıbı: 1 → "Level01"

    [Header("Yıldız Sayacı")]
    [SerializeField] private TMP_Text totalStarsText;         // "3 / 150"

    private readonly List<LevelButton> buttons = new List<LevelButton>();

    private void Start()
    {
        if (OpenOnMenuLoad)
        {
            OpenOnMenuLoad = false;
            Open();
        }
        else if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Open() / Close(): Butonlar (On Click) çağırır
    // ─────────────────────────────────────────────────────────────
    public void Open()
    {
        if (panel != null) panel.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        if (panel != null) panel.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────
    // Refresh(): Butonları (gerekirse) üret ve kilit/yıldız durumlarını kayıttan güncelle
    // ─────────────────────────────────────────────────────────────
    private void Refresh()
    {
        if (buttons.Count == 0) BuildButtons();

        for (int i = 0; i < buttons.Count; i++)
        {
            int levelNumber = i + 1;
            string sceneName = GetSceneName(levelNumber);

            bool unlocked = IsUnlocked(levelNumber);
            int stars = SaveSystem.GetStarCount(sceneName);
            Sprite numberSprite = (numberSprites != null && i < numberSprites.Length) ? numberSprites[i] : null;

            // Lambda: Her butona "tıklanınca bu sahneyi aç" görevini veriyoruz
            buttons[i].Setup(numberSprite, unlocked, stars, () => LoadLevel(sceneName));
        }

        if (totalStarsText != null)
        {
            totalStarsText.text = $"{SaveSystem.GetTotalStars()} / {levelCount * 3}";
        }
    }

    // ─────────────────────────────────────────────────────────────
    // BuildButtons(): Prefab'tan levelCount kadar buton üretir
    // ─────────────────────────────────────────────────────────────
    private void BuildButtons()
    {
        // Editörde örnek olarak bıraktığın butonları temizle
        for (int i = grid.childCount - 1; i >= 0; i--)
        {
            Destroy(grid.GetChild(i).gameObject);
        }

        for (int i = 0; i < levelCount; i++)
        {
            LevelButton button = Instantiate(buttonPrefab, grid);
            button.name = $"LevelButton_{i + 1:D2}";
            buttons.Add(button);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // IsUnlocked(): Bölüm açık mı?
    // ─────────────────────────────────────────────────────────────
    private bool IsUnlocked(int levelNumber)
    {
        string sceneName = GetSceneName(levelNumber);

        // Sahne Build Profiles'ta yoksa (bölüm henüz yapılmadıysa) kilitli
        if (!Application.CanStreamedLevelBeLoaded(sceneName)) return false;

        // 1. bölüm her zaman açık, diğerleri öncekini bitirince açılır
        if (levelNumber == 1) return true;
        return SaveSystem.IsCompleted(GetSceneName(levelNumber - 1));
    }

    private string GetSceneName(int levelNumber)
    {
        return string.Format(sceneNameFormat, levelNumber);
    }

    // ─────────────────────────────────────────────────────────────
    // LoadLevel(): Perde geçişiyle bölümü aç
    // ─────────────────────────────────────────────────────────────
    private void LoadLevel(string sceneName)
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