using TMPro;
using UnityEngine;
using UnityEngine.UI;

// BossHealthBar: Ekranın üstünde boss'un adını ve can çubuğunu gösterir.
// Can azaldığında çubuk yavaşça (yumuşak) iner. Görünürlüğü CanvasGroup ile yönetilir.
[RequireComponent(typeof(CanvasGroup))]
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;     // Boss'un adı
    [SerializeField] private Image fillImage;       // Dolu kısım (Image Type: Filled)
    [SerializeField] private float drainSpeed = 1.5f; // Çubuğun inme hızı (saniyede)

    private CanvasGroup canvasGroup;
    private float targetFill = 1f;

    private CanvasGroup Group
    {
        get
        {
            // Diğer scriptler Awake'ten önce çağırabilir, ilk ihtiyaçta al
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            return canvasGroup;
        }
    }

    private void Awake()
    {
        Group.blocksRaycasts = false;
        Hide();
    }

    // ─────────────────────────────────────────────────────────────
    // Show(): Çubuğu göster (dolu başlar)
    // ─────────────────────────────────────────────────────────────
    public void Show(string bossName)
    {
        if (nameText != null) nameText.text = bossName;
        targetFill = 1f;
        if (fillImage != null) fillImage.fillAmount = 1f;
        Group.alpha = 1f;
    }

    // SetFill(): 0 = boş, 1 = dolu
    public void SetFill(float value)
    {
        targetFill = Mathf.Clamp01(value);
    }

    public void Hide()
    {
        Group.alpha = 0f;
    }

    private void Update()
    {
        if (fillImage == null) return;

        // Çubuk hedef değere doğru yavaşça insin
        fillImage.fillAmount = Mathf.MoveTowards(fillImage.fillAmount, targetFill, drainSpeed * Time.deltaTime);
    }
}