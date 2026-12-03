using UnityEngine;

// RespawnManager: Karakterin öldüğünde nerede yeniden doğacağını hafızada tutan tekil yönetici.
// Start noktası ve Checkpoint'ler bu yöneticiye "yeni doğma noktası burası" diye haber verir.
public class RespawnManager : MonoBehaviour
{
    // Singleton: Herhangi bir scriptten "RespawnManager.Instance" ile ulaşılır
    public static RespawnManager Instance { get; private set; }

    // Hafızadaki yeniden doğma konumu. Dışarıdan okunabilir, sadece bu sınıf değiştirir.
    public Vector3 CurrentRespawnPoint { get; private set; }

    private void Awake()
    {
        // Tek yönetici kuralı
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // ─────────────────────────────────────────────────────────────
    // SetRespawnPoint(): Yeni doğma noktasını kaydeder.
    // Start ve Checkpoint scriptleri bunu çağırır.
    // ─────────────────────────────────────────────────────────────
    public void SetRespawnPoint(Vector3 newPoint)
    {
        CurrentRespawnPoint = newPoint;
        Debug.Log($"Yeniden doğma noktası kaydedildi: {newPoint}");
    }
}