using UnityEngine;
using UnityEngine.Audio;               // AudioMixer için
using UnityEngine.SceneManagement;     // Sahne değişimini dinlemek için

// SoundType: Oyundaki ses efekti türleri.
// "enum" = isimlendirilmiş sabit seçenekler listesi. Kodda yazım hatası riskini ortadan kaldırır:
// "zıplama sesini çal" demek için AudioManager.Instance.PlaySFX(SoundType.Jump) yazılır.
public enum SoundType
{
    Jump,
    DoubleJump,
    WallJump,
    Land,
    FruitCollect,
    Stomp,
    BoxHit,
    BoxBreak,
    Death,
    Respawn,
    Checkpoint,
    LevelComplete,
    ButtonClick
}

// AudioManager: Müzik ve ses efektlerini yöneten, sahneler arasında yaşayan tekil yönetici.
// - Sahneye göre müziği otomatik değiştirir (menü / bölüm)
// - PlaySFX ile ses efekti çalar
// - Müzik ve efekt ses seviyelerini Mixer'a uygular ve kalıcı olarak kaydeder
// Ses dosyası atanmamış yuvalar sessizce atlanır, hata vermez.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    // PlayerPrefs anahtarları (kayıt isimleri). "const" = asla değişmeyen sabit.
    public const string MusicVolumeKey = "MusicVolume";
    public const string SFXVolumeKey = "SFXVolume";
    private const float DefaultVolume = 0.8f; // İlk açılıştaki ses seviyesi (%80)

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Mixer ve Kaynaklar")]
    [SerializeField] private AudioMixer mixer;          // MainMixer
    [SerializeField] private AudioSource musicSource;   // Müziği çalan kaynak
    [SerializeField] private AudioSource sfxSource;     // Efektleri çalan kaynak

    [Header("Müzikler")]
    [SerializeField] private AudioClip menuMusic;       // Ana menü müziği
    [SerializeField] private AudioClip levelMusic;      // Bölüm müziği
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Ses Efektleri (Karakter)")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip doubleJumpClip;
    [SerializeField] private AudioClip wallJumpClip;
    [SerializeField] private AudioClip landClip;
    [SerializeField] private AudioClip deathClip;
    [SerializeField] private AudioClip respawnClip;

    [Header("Ses Efektleri (Dünya)")]
    [SerializeField] private AudioClip fruitCollectClip;
    [SerializeField] private AudioClip stompClip;
    [SerializeField] private AudioClip boxHitClip;
    [SerializeField] private AudioClip boxBreakClip;
    [SerializeField] private AudioClip checkpointClip;
    [SerializeField] private AudioClip levelCompleteClip;

    [Header("Ses Efektleri (Arayüz)")]
    [SerializeField] private AudioClip buttonClickClip;

    [Header("Çeşitlilik")]
    [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.08f; // Her çalışta perdeyi hafifçe değiştir (aynı ses tekrar tekrar sıkıcı gelmesin)

    // ─────────────────────────────────────────────────────────────
    // Awake(): Singleton kur ve sahne değişince silinmemesini sağla
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Yeni sahnede ikinci bir AudioManager var: zaten yaşayan bir tane olduğu için bunu sil
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject); // Sahne değişse de yaşamaya devam et
    }

    // ─────────────────────────────────────────────────────────────
    // Sahne yüklendiğinde haber al (abone ol / aboneliği bırak)
    // "+=" ile bir olaya fonksiyon bağlanır, "-=" ile çözülür.
    // ─────────────────────────────────────────────────────────────
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // ─────────────────────────────────────────────────────────────
    // Start(): Kayıtlı ses seviyelerini uygula ve ilk müziği başlat.
    // (Mixer ayarları Awake'te uygulanırsa Unity bazen yok sayar, bu yüzden Start'ta yapıyoruz.)
    // ─────────────────────────────────────────────────────────────
    private void Start()
    {
        ApplyVolume("MusicVolume", GetMusicVolume());
        ApplyVolume("SFXVolume", GetSFXVolume());
        PlayMusicForScene(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusicForScene(scene.name);
    }

    // ─────────────────────────────────────────────────────────────
    // MÜZİK
    // ─────────────────────────────────────────────────────────────
    private void PlayMusicForScene(string sceneName)
    {
        AudioClip clip = sceneName == menuSceneName ? menuMusic : levelMusic;
        PlayMusic(clip);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (musicSource == null) return;

        if (clip == null)
        {
            musicSource.Stop();
            return;
        }

        // Aynı müzik zaten çalıyorsa baştan başlatma (örn. bölümü yeniden başlatınca)
        if (musicSource.clip == clip && musicSource.isPlaying) return;

        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    // ─────────────────────────────────────────────────────────────
    // SES EFEKTLERİ
    // ─────────────────────────────────────────────────────────────
    public void PlaySFX(SoundType type)
    {
        if (sfxSource == null) return;

        AudioClip clip = GetClip(type);
        if (clip == null) return; // Yuva boşsa sessizce çık

        // Perdeyi hafifçe rastgele değiştir: 1.0 ± 0.08
        sfxSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);

        // PlayOneShot: Aynı kaynaktan üst üste birden fazla ses çalabilir (birbirini kesmez)
        sfxSource.PlayOneShot(clip);
    }

    // "switch" = bir değerin hangi seçeneğe eşit olduğuna göre farklı sonuç döndürür
    private AudioClip GetClip(SoundType type)
    {
        switch (type)
        {
            case SoundType.Jump:          return jumpClip;
            case SoundType.DoubleJump:    return doubleJumpClip != null ? doubleJumpClip : jumpClip; // Yoksa normal zıplama sesini kullan
            case SoundType.WallJump:      return wallJumpClip != null ? wallJumpClip : jumpClip;
            case SoundType.Land:          return landClip;
            case SoundType.FruitCollect:  return fruitCollectClip;
            case SoundType.Stomp:         return stompClip;
            case SoundType.BoxHit:        return boxHitClip;
            case SoundType.BoxBreak:      return boxBreakClip;
            case SoundType.Death:         return deathClip;
            case SoundType.Respawn:       return respawnClip;
            case SoundType.Checkpoint:    return checkpointClip;
            case SoundType.LevelComplete: return levelCompleteClip;
            case SoundType.ButtonClick:   return buttonClickClip;
            default:                      return null;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // SES SEVİYELERİ (0 = sessiz, 1 = tam ses)
    // ─────────────────────────────────────────────────────────────
    public float GetMusicVolume() => PlayerPrefs.GetFloat(MusicVolumeKey, DefaultVolume);
    public float GetSFXVolume()   => PlayerPrefs.GetFloat(SFXVolumeKey, DefaultVolume);

    public void SetMusicVolume(float value)
    {
        ApplyVolume("MusicVolume", value);
        PlayerPrefs.SetFloat(MusicVolumeKey, value); // Kalıcı olarak kaydet
    }

    public void SetSFXVolume(float value)
    {
        ApplyVolume("SFXVolume", value);
        PlayerPrefs.SetFloat(SFXVolumeKey, value);
    }

    // Kaydırıcının 0-1 değerini Mixer'ın anladığı desibele (dB) çevirip uygular.
    // Kulak sesi doğrusal değil logaritmik algılar: Log10 ile çeviri, kaydırıcının doğal hissettirmesini sağlar.
    // 1 → 0 dB (tam ses), 0.5 → -6 dB, 0.0001 → -80 dB (sessiz)
    private void ApplyVolume(string exposedParameter, float value)
    {
        if (mixer == null) return;

        float decibels = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
        mixer.SetFloat(exposedParameter, decibels);
    }
}