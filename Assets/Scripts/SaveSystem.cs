using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// ─────────────────────────────────────────────────────────────
// LevelSaveData: Tek bir bölümün kayıtlı bilgileri
// [Serializable]: JsonUtility bu sınıfı metne çevirebilsin
// ─────────────────────────────────────────────────────────────
[Serializable]
public class LevelSaveData
{
    public string sceneName;                 // Bölümün sahne adı (örn. "Level01")
    public bool completed;                   // En az bir kez bitirildi mi?
    public bool[] stars = new bool[3];       // Kazanılmış yıldızlar (her biri ayrı hatırlanır)
    public int bestScore;                    // En yüksek puan
    public float bestTime = -1f;             // En iyi süre (-1 = henüz yok)
    public int bestFruits;                   // En çok toplanan meyve

    // Kazanılmış yıldız sayısı (kaydedilmez, her seferinde hesaplanır)
    public int StarCount
    {
        get
        {
            int count = 0;
            if (stars == null) return 0;
            foreach (bool star in stars)
            {
                if (star) count++;
            }
            return count;
        }
    }
}

// ─────────────────────────────────────────────────────────────
// SaveData: Kayıt dosyasının tamamı
// ─────────────────────────────────────────────────────────────
[Serializable]
public class SaveData
{
    public int version = 1;                                      // İleride dosya yapısı değişirse eski kayıtları tanımak için
    public List<LevelSaveData> levels = new List<LevelSaveData>();
}

// ─────────────────────────────────────────────────────────────
// SaveSystem: Oyuncunun ilerlemesini JSON dosyasına yazar ve okur.
// static: Sahneye eklenmez, her scriptten SaveSystem.X() diye çağrılır.
// ─────────────────────────────────────────────────────────────
public static class SaveSystem
{
    private const string FileName = "save.json";

    private static SaveData data;   // Hafızadaki kayıt (ilk ihtiyaç anında dosyadan okunur)

    // Kayıt dosyasının tam yolu
    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    // Kayda ilk erişimde dosyayı otomatik yükle
    private static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Load(): Dosyayı oku. Dosya yoksa veya bozuksa boş bir kayıtla başla.
    // ─────────────────────────────────────────────────────────────
    public static void Load()
    {
        data = null;

        // try-catch: Dosya okurken hata olursa oyun çökmesin, uyarı verip devam etsin
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                data = JsonUtility.FromJson<SaveData>(json);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: Kayıt okunamadı, yeni kayıt başlatılıyor. Hata: {e.Message}");
        }

        if (data == null) data = new SaveData();
        if (data.levels == null) data.levels = new List<LevelSaveData>();
    }

    // ─────────────────────────────────────────────────────────────
    // Save(): Hafızadaki kaydı dosyaya yaz
    // ─────────────────────────────────────────────────────────────
    public static void Save()
    {
        try
        {
            // true: JSON'u okunaklı (girintili) yaz
            string json = JsonUtility.ToJson(Data, true);
            File.WriteAllText(FilePath, json);
        }
        catch (Exception e)
        {
            Debug.LogError($"SaveSystem: Kayıt yazılamadı! Hata: {e.Message}");
        }
    }

    // ─────────────────────────────────────────────────────────────
    // GetLevel(): Bir bölümün kaydı (hiç oynanmadıysa null)
    // ─────────────────────────────────────────────────────────────
    public static LevelSaveData GetLevel(string sceneName)
    {
        foreach (LevelSaveData level in Data.levels)
        {
            if (level.sceneName == sceneName) return level;
        }
        return null;
    }

    private static LevelSaveData GetOrCreateLevel(string sceneName)
    {
        LevelSaveData level = GetLevel(sceneName);
        if (level == null)
        {
            level = new LevelSaveData { sceneName = sceneName };
            Data.levels.Add(level);
        }
        if (level.stars == null || level.stars.Length != 3) level.stars = new bool[3];
        return level;
    }

    // ─────────────────────────────────────────────────────────────
    // RecordResult(): Bölüm sonucunu kayda işle (eskisiyle birleştir) ve dosyaya yaz.
    // Dönüş: true = yeni rekor puan
    // ─────────────────────────────────────────────────────────────
    public static bool RecordResult(string sceneName, LevelResult result)
    {
        LevelSaveData level = GetOrCreateLevel(sceneName);
        bool newRecord = false;

        level.completed = true;

        if (result != null)
        {
            // Yıldızlar: önce kazanılanlar kaybolmaz, yeniler eklenir ("|=" → VEYA)
            for (int i = 0; i < 3 && i < result.Stars.Length; i++)
            {
                level.stars[i] |= result.Stars[i];
            }

            if (result.Score > level.bestScore)
            {
                level.bestScore = result.Score;
                newRecord = true;
            }

            if (level.bestTime < 0f || result.Time < level.bestTime)
            {
                level.bestTime = result.Time;
            }

            level.bestFruits = Mathf.Max(level.bestFruits, result.Fruits);
        }

        Save();

        Debug.Log($"💾 Kaydedildi: {sceneName} | ⭐ {level.StarCount}/3 | En iyi puan: {level.bestScore} | " +
                  $"En iyi süre: {level.bestTime:F1} sn{(newRecord ? " | 🏆 YENİ REKOR!" : "")}");

        return newRecord;
    }

    // ─────────────────────────────────────────────────────────────
    // KISAYOLLAR (bölüm seçim ekranı kullanacak)
    // ─────────────────────────────────────────────────────────────
    public static bool IsCompleted(string sceneName)
    {
        LevelSaveData level = GetLevel(sceneName);
        return level != null && level.completed;
    }

    public static int GetStarCount(string sceneName)
    {
        LevelSaveData level = GetLevel(sceneName);
        return level != null ? level.StarCount : 0;
    }

    public static int GetTotalStars()
    {
        int total = 0;
        foreach (LevelSaveData level in Data.levels)
        {
            total += level.StarCount;
        }
        return total;
    }

    // ─────────────────────────────────────────────────────────────
    // DeleteAll(): Tüm ilerlemeyi sil (test için ve ileride "Kaydı Sıfırla" butonu için)
    // ─────────────────────────────────────────────────────────────
    public static void DeleteAll()
    {
        data = new SaveData();

        try
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: Kayıt dosyası silinemedi. Hata: {e.Message}");
        }

        Debug.Log("🗑️ Tüm kayıt silindi.");
    }
}