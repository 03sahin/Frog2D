using UnityEditor;
using UnityEngine;

// SaveSystemMenu: Unity'nin üst menüsüne "Frog2D" menüsü ekler (sadece editörde).
// Kayıt dosyasını açmak ve test için silmek kolaylaşır.
public static class SaveSystemMenu
{
    // [MenuItem]: Bu fonksiyonu üst menüye bir seçenek olarak ekler
    [MenuItem("Frog2D/Kayıt Dosyasını Göster")]
    private static void ShowSaveFile()
    {
        if (System.IO.File.Exists(SaveSystem.FilePath))
        {
            // Dosyanın bulunduğu klasörü Windows Gezgini'nde aç ve dosyayı seç
            EditorUtility.RevealInFinder(SaveSystem.FilePath);
        }
        else
        {
            EditorUtility.DisplayDialog("Kayıt", "Henüz kayıt dosyası yok. Bir bölüm bitir.", "Tamam");
        }
    }

    [MenuItem("Frog2D/Kaydı Sil")]
    private static void DeleteSave()
    {
        bool confirm = EditorUtility.DisplayDialog(
            "Kaydı Sil",
            "Tüm ilerleme (bitirilen bölümler, yıldızlar, rekorlar) silinecek. Emin misin?",
            "Sil", "Vazgeç");

        if (confirm) SaveSystem.DeleteAll();
    }

    [MenuItem("Frog2D/Kaydı Console'a Yaz")]
    private static void PrintSave()
    {
        SaveSystem.Load();

        if (System.IO.File.Exists(SaveSystem.FilePath))
        {
            Debug.Log("📄 Kayıt dosyası:\n" + System.IO.File.ReadAllText(SaveSystem.FilePath));
        }
        else
        {
            Debug.Log("📄 Kayıt dosyası henüz yok.");
        }
    }
}