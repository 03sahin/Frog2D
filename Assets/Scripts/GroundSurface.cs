using UnityEngine;

// GroundSurface: Bir zemin yüzeyinin (buz, çamur, kum) karakter hareketine ve efektlerine etkilerini tutar.
// Yüzey Tilemap'ine (veya yüzey şeridine) eklenir.
public class GroundSurface : MonoBehaviour
{
    [Header("Hareket Etkileri")]
    [SerializeField, Range(0.1f, 2f)] private float speedMultiplier = 1f;          // Koşma hızı çarpanı
    [SerializeField, Range(0.01f, 1f)] private float accelerationMultiplier = 1f;  // Hızlanma çarpanı (küçük = kaygan)
    [SerializeField, Range(0.1f, 2f)] private float jumpMultiplier = 1f;           // Zıplama gücü çarpanı

    [Header("Görsel")]                                                             // YENİ
    [SerializeField] private Sprite dustSprite;   // YENİ: Bu yüzeyde ayaktan çıkacak toz görseli (boşsa normal toz)

    public float SpeedMultiplier => speedMultiplier;
    public float AccelerationMultiplier => accelerationMultiplier;
    public float JumpMultiplier => jumpMultiplier;
    public Sprite DustSprite => dustSprite;       // YENİ
}