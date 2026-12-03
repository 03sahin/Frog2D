using UnityEngine;

// PlayerCombo: Karakterin yere değmeden arka arkaya kaç düşman ezdiğini sayar ve puan çarpanını hesaplar.
// Karakter yere değdiğinde kombo sıfırlanır.
// Çarpan sırası: 1. ezme x1, 2. ezme x2, 3. ezme x4, 4. ve sonrası x8
[RequireComponent(typeof(PlayerMovement))]
public class PlayerCombo : MonoBehaviour
{
    [SerializeField] private int maxMultiplier = 8; // Çarpanın ulaşabileceği en yüksek değer

    private PlayerMovement movement;
    private int comboCount; // Yere değmeden yapılan ezme sayısı

    // Diğer scriptler (ileride ekrandaki HUD) güncel kombo sayısını okuyabilsin
    public int ComboCount => comboCount;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
    }

    private void FixedUpdate()
    {
        // Karakter gerçekten yerde duruyorsa kombo biter
        if (movement.IsGrounded)
        {
            comboCount = 0;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // RegisterStomp(): Bir düşman ezildiğinde çağrılır. Komboyu artırır ve bu ezmenin çarpanını döndürür.
    // "int" dönüş tipi = Bu fonksiyon çağıran scripte bir sayı geri verir.
    // ─────────────────────────────────────────────────────────────
    public int RegisterStomp()
    {
        comboCount++;

        // Çarpan = 2 üzeri (comboCount - 1) → 1, 2, 4, 8, 16...
        // "1 << n" ifadesi 2'nin n. kuvvetini hesaplamanın hızlı bir yoludur: 1<<0 = 1, 1<<1 = 2, 1<<2 = 4, 1<<3 = 8
        // Çok büyük sayılara taşmasın diye üs değerini 30 ile sınırlıyoruz.
        int exponent = Mathf.Min(comboCount - 1, 30);
        int multiplier = 1 << exponent;

        // Mathf.Min iki sayıdan küçüğünü seçer → çarpan hiçbir zaman maxMultiplier'ı (8) geçmez
        return Mathf.Min(multiplier, maxMultiplier);
    }
}