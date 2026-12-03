using UnityEngine;
using Unity.Cinemachine;

// CameraShake: Ekran sarsıntısını tek bir yerden yöneten tekil yönetici.
// Ayarlar menüsünden kapatılabilir (PlayerPrefs'te "ScreenShake" = 0 ise sarsıntı yapılmaz).
[RequireComponent(typeof(CinemachineImpulseSource))]
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    // YENİ: Ayarlar menüsünün kullandığı kayıt anahtarı (1 = açık, 0 = kapalı)
    public const string ScreenShakeKey = "ScreenShake";

    [SerializeField] private float globalStrength = 1f;

    private CinemachineImpulseSource impulseSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        impulseSource = GetComponent<CinemachineImpulseSource>();
    }

    // YENİ: Sahne kapanırken Instance'ı temizle
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // YENİ: Sarsıntı ayarlardan açık mı? (Kayıt yoksa varsayılan: açık)
    public static bool IsEnabled => PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;

    public void Shake(float force)
    {
        if (impulseSource == null) return;
        if (globalStrength <= 0f) return;
        if (!IsEnabled) return; // YENİ: Ayarlardan kapatıldıysa sarsma

        impulseSource.GenerateImpulseWithForce(force * globalStrength);
    }
}