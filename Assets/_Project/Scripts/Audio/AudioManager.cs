using UnityEngine;

/// <summary>
/// Müzik ve efekt sesleri. Her sahneye bir tane koy (Music Source + Sfx Source iki AudioSource).
/// Oyun akışı seslerini (yakalanma, level bitti) event'lerden dinler.
/// Genel ses seviyesi VolumeSettings ile AudioListener.volume üzerinden ayarlanır.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Kaynaklar")]
    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioSource sfxSource;

    [Header("Müzik")]
    [SerializeField] AudioClip musicClip;
    [SerializeField, Range(0f, 1f)] float musicVolume = 0.5f;

    [Header("Oyun akışı sesleri")]
    [SerializeField] AudioClip caughtSfx;
    [SerializeField] AudioClip levelCompleteSfx;

    void Awake()
    {
        Instance = this;

        if (musicSource != null && musicClip != null)
        {
            musicSource.clip = musicClip;
            musicSource.loop = true;
            musicSource.volume = musicVolume;
            musicSource.Play();
        }
    }

    void OnEnable()
    {
        GameEvents.PlayerCaught += OnPlayerCaught;
        GameEvents.LevelCompleted += OnLevelCompleted;
    }

    void OnDisable()
    {
        GameEvents.PlayerCaught -= OnPlayerCaught;
        GameEvents.LevelCompleted -= OnLevelCompleted;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Tek seferlik efekt çalar. Clip boşsa sessizce atlar.</summary>
    public void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    void OnPlayerCaught() => PlaySfx(caughtSfx);
    void OnLevelCompleted() => PlaySfx(levelCompleteSfx);
}
