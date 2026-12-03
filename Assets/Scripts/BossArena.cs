using System.Collections;
using UnityEngine;

// BossArena: Boss dövüşünü yönetir.
// - Oyuncu arenaya girince kapılar kapanır, kısa süre sonra boss prefab'tan üretilir, can çubuğu açılır
// - Boss ölünce kapılar açılır ve kupa belirir
// - Oyuncu ölürse dövüş sıfırlanır: boss silinir, kapılar açılır, tekrar girince baştan başlar
// Arena objesine eklenir; objenin Box Collider 2D'si (Is Trigger) arenanın "giriş algılama" alanıdır.
[RequireComponent(typeof(Collider2D))]
public class BossArena : MonoBehaviour
{
    private enum FightState
    {
        Waiting,   // Oyuncu henüz girmedi
        Fighting,  // Dövüş sürüyor
        Won        // Boss yenildi
    }

    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Boss")]
    [SerializeField] private Enemy bossPrefab;          // Skull prefab'ı (Project'ten)
    [SerializeField] private Transform bossSpawnPoint;  // Boss'un belireceği nokta (arenanın ortası)
    [SerializeField] private float bossSpawnDelay = 1f; // Kapı kapandıktan kaç sn sonra boss gelsin
    [SerializeField] private string bossName = "KAFATASI";

    [Header("Kapılar")]
    [SerializeField] private GameObject[] gates;        // Dövüş sırasında kapanacak kapılar

    [Header("Ödül")]
    [SerializeField] private GameObject trophy;         // Boss yenilince belirecek kupa (EndTrophy)
    [SerializeField] private float trophyDelay = 1.2f;  // Boss öldükten kaç sn sonra kupa gelsin

    [Header("Arayüz")]
    [SerializeField] private BossHealthBar healthBar;

    [Header("Efekt")]
    [SerializeField] private float gateShake = 0.3f;
    [SerializeField] private float winShake = 0.5f;
    [SerializeField] private float resetDelay = 0.8f;   // Oyuncu ölünce dövüş kaç sn sonra sıfırlansın (perde kapanmış olsun)

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private FightState state = FightState.Waiting;
    private Enemy boss;
    private PlayerHealth player;
    private int bossMaxHits;
    private bool isResetting;

    private void Start()
    {
        SetGates(false);
        if (trophy != null) trophy.SetActive(false);
        if (healthBar != null) healthBar.Hide();
    }

    // ─────────────────────────────────────────────────────────────
    // OnTriggerEnter2D(): Oyuncu arenaya girdi mi?
    // ─────────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (state != FightState.Waiting || isResetting) return;
        if (!other.CompareTag("Player")) return;

        player = other.GetComponent<PlayerHealth>();
        if (player == null || player.IsDead) return;

        StartCoroutine(StartFight());
    }

    // ─────────────────────────────────────────────────────────────
    // StartFight(): Kapıları kapat → bekle → boss'u üret → can çubuğunu aç
    // ─────────────────────────────────────────────────────────────
    private IEnumerator StartFight()
    {
        state = FightState.Fighting;

        SetGates(true);
        Shake(gateShake);
        SFX.Play(SoundType.BoxBreak);

        yield return new WaitForSeconds(bossSpawnDelay);

        // Beklerken oyuncu öldüyse vazgeç
        if (state != FightState.Fighting || isResetting) yield break;

        boss = Instantiate(bossPrefab, bossSpawnPoint.position, Quaternion.identity);
        bossMaxHits = Mathf.Max(1, boss.HitsRemaining);
        boss.Hurt += OnBossHurt;

        if (healthBar != null) healthBar.Show(bossName);
        Shake(gateShake);
    }

    // Boss her yaralandığında can çubuğunu güncelle
    private void OnBossHurt(int hitsRemaining)
    {
        if (healthBar != null) healthBar.SetFill((float)hitsRemaining / bossMaxHits);
    }

    // ─────────────────────────────────────────────────────────────
    // Update(): Boss öldü mü? Oyuncu öldü mü?
    // ─────────────────────────────────────────────────────────────
    private void Update()
    {
        if (state != FightState.Fighting || isResetting) return;

        if (boss != null && boss.IsDead)
        {
            StartCoroutine(WinRoutine());
            return;
        }

        if (player != null && player.IsDead)
        {
            StartCoroutine(ResetFight());
        }
    }

    // ─────────────────────────────────────────────────────────────
    // WinRoutine(): Boss yenildi → kapılar açılır, kupa belirir
    // ─────────────────────────────────────────────────────────────
    private IEnumerator WinRoutine()
    {
        state = FightState.Won;
        if (boss != null) boss.Hurt -= OnBossHurt;
        if (healthBar != null) healthBar.SetFill(0f);

        Shake(winShake);

        yield return new WaitForSeconds(trophyDelay);

        if (healthBar != null) healthBar.Hide();
        SetGates(false);

        if (trophy != null) trophy.SetActive(true);
        Shake(gateShake);
        SFX.Play(SoundType.Checkpoint);
    }

    // ─────────────────────────────────────────────────────────────
    // ResetFight(): Oyuncu öldü → boss silinir, kapılar açılır, tekrar girişe hazır
    // ─────────────────────────────────────────────────────────────
    private IEnumerator ResetFight()
    {
        isResetting = true;

        // Ölüm animasyonu ve perde kapanırken bekle (oyuncu sıfırlamayı görmesin)
        yield return new WaitForSeconds(resetDelay);

        if (boss != null)
        {
            boss.Hurt -= OnBossHurt;
            Destroy(boss.gameObject);
            boss = null;
        }

        SetGates(false);
        if (healthBar != null) healthBar.Hide();

        state = FightState.Waiting;
        isResetting = false;
    }

    // ─────────────────────────────────────────────────────────────
    // YARDIMCI FONKSİYONLAR
    // ─────────────────────────────────────────────────────────────
    private void SetGates(bool closed)
    {
        if (gates == null) return;
        foreach (GameObject gate in gates)
        {
            if (gate != null) gate.SetActive(closed);
        }
    }

    private void Shake(float force)
    {
        if (force > 0f && CameraShake.Instance != null) CameraShake.Instance.Shake(force);
    }
}