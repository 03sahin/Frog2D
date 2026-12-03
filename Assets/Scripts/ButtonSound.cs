using UnityEngine;
using UnityEngine.UI;

// ButtonSound: Eklendiği butona tıklandığında tıklama sesi çalar.
// Her butona bu bileşeni eklemek yeterli. On Click listesinde ayrıca bir şey bağlamaya gerek yok.
[RequireComponent(typeof(Button))]
public class ButtonSound : MonoBehaviour
{
    private void Awake()
    {
        // AddListener: Butonun tıklanma olayına kodla bir fonksiyon bağlar
        // "() => ..." kısa fonksiyon yazımıdır: "tıklanınca şunu yap"
        GetComponent<Button>().onClick.AddListener(() => SFX.Play(SoundType.ButtonClick));
    }
}