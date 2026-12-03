using System;
using UnityEngine;

// Enemy: Tüm düşmanların ortak davranışı: ezilme, dayanıklılık, ölüm, temas hasarı.
// - maxHits: Kaç ezmede ölür. Ölmeyen ezmelerde "Hurt" olayı yayınlanır
// - spawnOnDeath: Ölünce yerine fırlatılacak objeler (bölünen taşlar, salyangoz kabuğu vb.)
// - vanishOnDeath: Ölünce düşmek yerine anında yok olur (yerine başka objeler bırakan düşmanlar için)
// - Kill(): Ezilmeden doğrudan öldürme (kayan kabuk vb.)
public class Enemy : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────
    // AYARLAR
    // ─────────────────────────────────────────────────────────────
    [Header("Ezilme")] 
    [SerializeField] private int baseScore = 100;
    [SerializeField] private float playerBounceForce = 12f;

    [Header("Dayanıklılık")]
    [SerializeField] private int maxHits = 1;
    [SerializeField] private float hurtInvulnerability = 0.3f;

    [Header("Temas Hasarı")]
    [SerializeField] private bool damagesOnContact = true;
    [SerializeField] private float topContactTolerance = 0.2f;

    [Header("Ölüm")]
    [SerializeField] private float deathPopForce = 4f;
    [SerializeField] private float destroyDelay = 2f;
    [SerializeField] private bool vanishOnDeath = false;   // YENİ: Ölünce düşmek yerine anında kaybolsun mu?

    [Header("Ölünce Çıkacaklar")]
    [SerializeField] private GameObject[] spawnOnDeath;
    [SerializeField] private Vector2 spawnLaunchVelocity = new Vector2(3f, 7f);

    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int HurtHash = Animator.StringToHash("Hurt");

    public event Action<int> Hurt;

    // ─────────────────────────────────────────────────────────────
    // İÇ DEĞİŞKENLER
    // ─────────────────────────────────────────────────────────────
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;   // YENİ
    private Collider2D bodyCollider;
    private Collider2D[] colliders;
    private bool isDead;
    private int hitsTaken;
    private float protectedUntil;

    public bool IsDead => isDead;
    public int HitsRemaining => maxHits - hitsTaken;

    // YENİ: Temas hasarı dışarıdan açılıp kapatılabilir (örn. dikenlerini çeken kaplumbağa zararsız olur)
    public bool DamagesOnContact
    {
        get => damagesOnContact;
        set => damagesOnContact = value;
    }

    // ─────────────────────────────────────────────────────────────
    // Awake()
    // ─────────────────────────────────────────────────────────────
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>(); // YENİ
        bodyCollider = GetComponent<Collider2D>();
        colliders = GetComponentsInChildren<Collider2D>();

        protectedUntil = Time.time + hurtInvulnerability;
    }

    // ─────────────────────────────────────────────────────────────
    // Temas hasarı
    // ─────────────────────────────────────────────────────────────
    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamagePlayer(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision);
    }

    private void TryDamagePlayer(Collision2D collision)
    {
        if (isDead || !damagesOnContact) return;
        if (Time.time < protectedUntil) return;
        if (!collision.collider.CompareTag("Player")) return;

        PlayerHealth health = collision.collider.GetComponent<PlayerHealth>();
        if (health == null || health.IsDead) return;

        Bounds playerBounds = collision.collider.bounds;
        Bounds enemyBounds = bodyCollider.bounds;
        bool cameFromAbove = playerBounds.min.y >= enemyBounds.max.y - topContactTolerance;

        if (cameFromAbove) return;

        health.Die();
    }

    // ─────────────────────────────────────────────────────────────
    // OnStomped(): Karakter tepeye düştüğünde StompZone tarafından çağrılır
    // ─────────────────────────────────────────────────────────────
    public void OnStomped(GameObject player)
    {
        if (isDead) return;
        if (Time.time < protectedUntil) return;

        int multiplier = 1;
        PlayerCombo combo = player.GetComponent<PlayerCombo>();
        if (combo != null)
        {
            multiplier = combo.RegisterStomp();
        }

        AddScore(baseScore * multiplier);
        Debug.Log($"Düşman ezildi! Kombo x{multiplier} → +{baseScore * multiplier} puan");
        ComboDisplay.Show(multiplier);

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.Bounce(playerBounceForce);
        }

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.3f);
        }
        SFX.Play(SoundType.Stomp);

        hitsTaken++;

        if (hitsTaken >= maxHits)
        {
            Die();
        }
        else
        {
            TakeHurt();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // YENİ: Kill(): Ezilmeden, kalan can sayısına bakmadan doğrudan öldürür (kayan kabuk vb.)
    // ─────────────────────────────────────────────────────────────
    public void Kill()
    {
        if (isDead) return;

        AddScore(baseScore);

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.2f);
        }
        SFX.Play(SoundType.Stomp);

        Die();
    }

    // YENİ: Puan ekleme (tekrar yazmamak için ayrı fonksiyon)
    private void AddScore(int points)
    {
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(points);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // TakeHurt(): Ölmeyen ezme
    // ─────────────────────────────────────────────────────────────
    private void TakeHurt()
    {
        protectedUntil = Time.time + hurtInvulnerability;

        if (animator != null && HasParameter(HurtHash))
        {
            animator.SetTrigger(HurtHash);
        }

        Hurt?.Invoke(HitsRemaining);
    }

    private bool HasParameter(int parameterHash)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == parameterHash) return true;
        }
        return false;
    }

    // ─────────────────────────────────────────────────────────────
    // Die(): Davranışları durdur → (anında yok ol VEYA Hit animasyonuyla düş) → çıkacakları fırlat
    // ─────────────────────────────────────────────────────────────
    private void Die()
    {
        isDead = true;

        foreach (MonoBehaviour behaviour in GetComponents<MonoBehaviour>())
        {
            if (behaviour != this)
            {
                behaviour.enabled = false;
            }
        }

        foreach (Collider2D col in colliders)
        {
            col.enabled = false;
        }

        foreach (ParticleSystem effect in GetComponentsInChildren<ParticleSystem>())
        {
            effect.Stop();
        }

        SpawnOnDeath();

        if (vanishOnDeath)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            Destroy(gameObject);
            return;
        }

        if (animator != null) animator.SetTrigger(HitHash);

        // YENİ: Uçan düşmanların yerçekimi 0'dır. Ölünce aşağı düşebilmeleri için yerçekimini aç.
        if (rb.gravityScale <= 0f)
        {
            rb.gravityScale = 3f;
        }

        rb.linearVelocity = new Vector2(0f, deathPopForce);

        Destroy(gameObject, destroyDelay);
    }

    // ─────────────────────────────────────────────────────────────
    // SpawnOnDeath(): Listedeki objeleri ölüm noktasından sağa ve sola fırlatır
    // ─────────────────────────────────────────────────────────────
    private void SpawnOnDeath()
    {
        if (spawnOnDeath == null) return;

        for (int i = 0; i < spawnOnDeath.Length; i++)
        {
            if (spawnOnDeath[i] == null) continue;

            float side = (i % 2 == 0) ? -1f : 1f;

            GameObject spawned = Instantiate(spawnOnDeath[i], transform.position, Quaternion.identity);

            Rigidbody2D spawnedBody = spawned.GetComponent<Rigidbody2D>();
            if (spawnedBody != null)
            {
                spawnedBody.linearVelocity = new Vector2(side * spawnLaunchVelocity.x, spawnLaunchVelocity.y);
            }

            EnemyPatrol spawnedPatrol = spawned.GetComponent<EnemyPatrol>();
            if (spawnedPatrol != null)
            {
                spawnedPatrol.SetDirection(side);
            }
        }
    }
}