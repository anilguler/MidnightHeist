using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menüdeki ses seviyesi kaydırıcısı (Slider, 0..1). Değer PlayerPrefs'e kaydedilir
/// ve oyun açılırken otomatik uygulanır. Hem ana menüye hem pause paneline ekleyebilirsin.
/// </summary>
public class VolumeSettings : MonoBehaviour
{
    const string Key = "MasterVolume";
    const float DefaultVolume = 0.8f;

    [SerializeField] Slider slider;

    /// <summary>Hangi sahne açılırsa açılsın kaydedilmiş ses seviyesini uygular.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplySavedVolume()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(Key, DefaultVolume);
    }

    void Awake()
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(Key, DefaultVolume));
        slider.onValueChanged.AddListener(OnVolumeChanged);
    }

    void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnVolumeChanged);
    }

    void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(Key, value);
    }
}
