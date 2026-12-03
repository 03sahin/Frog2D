using UnityEngine;

// SFX: Ses efekti çalmak için kısa yol.
// Her scriptte uzun uzun AudioManager kontrolü yazmak yerine: SFX.Play(SoundType.Jump);
// "static class" = Objeye eklenmez, sahnede bulunmaz. Her yerden doğrudan çağrılabilir bir araç kutusudur.
public static class SFX
{
    public static void Play(SoundType type)
    {
        // AudioManager sahnede yoksa (örn. test sahnesi) sessizce hiçbir şey yapma
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(type);
        }
    }
}