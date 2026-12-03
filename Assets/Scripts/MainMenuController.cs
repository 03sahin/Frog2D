using UnityEngine;

// MainMenuController: Ana menü butonlarının yaptığı işler.
// Butonların "On Click" listesine bu scriptin fonksiyonları bağlanır.
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string firstLevelScene = "Level01"; // Play'e basınca açılacak sahne

    // ─────────────────────────────────────────────────────────────
    // PlayGame(): Play butonu → ilk bölümü yükle
    // "public" olmak ZORUNDA: Unity'nin buton sistemi sadece public fonksiyonları listeler
    // ─────────────────────────────────────────────────────────────
    public void PlayGame()
    {
        if (ScreenTransition.Instance != null)
        {
            ScreenTransition.Instance.LoadScene(firstLevelScene); // Perdeli geçiş
        }
        else
        {
            // Perde yoksa doğrudan yükle
            UnityEngine.SceneManagement.SceneManager.LoadScene(firstLevelScene);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // QuitGame(): Çıkış butonu → oyunu kapat
    // ─────────────────────────────────────────────────────────────
    public void QuitGame()
    {
        Debug.Log("Oyundan çıkılıyor...");

        // "#if UNITY_EDITOR" = Bu satırlar SADECE Unity editöründe derlenir.
        // Editörde Application.Quit() çalışmaz, bu yüzden Play modunu durduruyoruz.
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit(); // Gerçek oyunda (PC/telefon) uygulamayı kapatır
#endif
    }
}