using System;
using UnityEngine;
using UnityEngine.UI;

// LevelButton: Bölüm seçim ekranındaki tek bir bölüm butonu.
// Numara görselini, kilidi ve kazanılan yıldızları gösterir.
// LevelSelectMenu bu butondan 50 tane üretir ve her birini Setup() ile ayarlar.
public class LevelButton : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Parçalar")]
    [SerializeField] private Image numberImage;       // Bölüm numarası görseli (01, 02...)
    [SerializeField] private GameObject lockIcon;     // Kilit simgesi
    [SerializeField] private Image[] starImages;      // 3 küçük yıldız

    [Header("Görseller")]
    [SerializeField] private Sprite starFull;
    [SerializeField] private Sprite starEmpty;

    [Header("Kilitli Görünüm")]
    [SerializeField] private Color lockedTint = new Color(0.45f, 0.45f, 0.5f, 1f); // Kilitliyken numara soluk görünsün

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Button button;
    private Action onClick;   // Tıklanınca ne olacağı (LevelSelectMenu verir)

    // ─────────────────────────────────────────────────────────────
    // Setup(): Butonu ayarla
    // numberSprite: numara görseli · unlocked: açık mı · stars: kazanılan yıldız (0-3) · clickAction: tıklanınca çalışacak
    // ─────────────────────────────────────────────────────────────
    public void Setup(Sprite numberSprite, bool unlocked, int stars, Action clickAction)
    {
        // Button bileşenini ilk kullanımda al (panel kapalıyken üretilirse Awake henüz çalışmamış olabilir)
        if (button == null)
        {
            button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(HandleClick);
        }

        onClick = clickAction;

        // Numara
        if (numberImage != null)
        {
            if (numberSprite != null) numberImage.sprite = numberSprite;
            numberImage.color = unlocked ? Color.white : lockedTint;
        }

        // Kilit
        if (lockIcon != null) lockIcon.SetActive(!unlocked);

        // Yıldızlar: kilitliyse hiç gösterme
        if (starImages != null)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                starImages[i].gameObject.SetActive(unlocked);
                starImages[i].sprite = i < stars ? starFull : starEmpty;
            }
        }

        // Kilitliyse tıklanamasın
        if (button != null) button.interactable = unlocked;
    }

    private void HandleClick()
    {
        onClick?.Invoke(); // "?." → onClick boş değilse çalıştır
    }
}