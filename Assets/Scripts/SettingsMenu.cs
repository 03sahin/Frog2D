using UnityEngine;
using UnityEngine.UI;   // Slider ve Toggle için

// SettingsMenu: Ayarlar panelini açar/kapatır, kaydırıcı ve düğmelerin değerlerini kaydeder.
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Toggle screenShakeToggle;

    private void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────
    // Open(): Paneli aç ve kayıtlı değerleri kaydırıcılara yükle (Ayarlar butonu)
    // ─────────────────────────────────────────────────────────────
    public void Open()
    {
        float music = AudioManager.Instance != null ? AudioManager.Instance.GetMusicVolume() : 0.8f;
        float sfx = AudioManager.Instance != null ? AudioManager.Instance.GetSFXVolume() : 0.8f;

        // SetValueWithoutNotify: Değeri ayarla ama "değer değişti" olayını tetikleme
        // (Yoksa panel açılırken kaydırıcılar gereksiz yere kayıt yapardı)
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(music);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
        if (screenShakeToggle != null) screenShakeToggle.SetIsOnWithoutNotify(CameraShake.IsEnabled);

        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    // ─────────────────────────────────────────────────────────────
    // Close(): Ayarları diske yaz ve paneli kapat (Kapat butonu)
    // ─────────────────────────────────────────────────────────────
    public void Close()
    {
        PlayerPrefs.Save(); // Değişiklikleri hemen kalıcı hâle getir
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────
    // Kaydırıcı ve düğme olayları (Inspector'daki On Value Changed listelerine bağlanır)
    // ─────────────────────────────────────────────────────────────
    public void OnMusicVolumeChanged(float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(value);
    }

    public void OnSFXVolumeChanged(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(value);
            AudioManager.Instance.PlaySFX(SoundType.ButtonClick); // Seviyeyi duyarak ayarlayabilsin (ses atanınca çalışır)
        }
    }

    public void OnScreenShakeChanged(bool isOn)
    {
        PlayerPrefs.SetInt(CameraShake.ScreenShakeKey, isOn ? 1 : 0);
    }
}