using UnityEngine;

/// <summary>
/// Muhafızın 3D (uzamsal) sesleri. Yapay zekâ mantığı içermez; yalnızca dinler.
/// - Adım döngüsü: muhafız hareket ettikçe çalar, uzaklaştıkça kısılır, sağ/sol kanala göre konumlanır.
/// - Uyarı sesi: GuardVision oyuncuyu ilk gördüğü anda bir kez çalar (bekleme süreli).
/// 2D oyunda kamera z = -10'da durduğu için mesafe ayarları bu farkı hesaba katar.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class GuardAudio : MonoBehaviour
{
    [SerializeField] AudioClip stepsLoop;
    [SerializeField] AudioClip alertClip;
    [SerializeField] GuardVision vision;

    [Header("3D ses ayarları (dünya birimi)")]
    [SerializeField] float fullVolumeDistance = 2f;
    [SerializeField] float silentDistance = 12f;
    [SerializeField, Range(0f, 1f)] float stepsVolume = 0.7f;
    [SerializeField] float alertCooldown = 3f;

    Rigidbody2D rb;
    AudioSource stepsSource;
    AudioSource alertSource;
    bool sawPlayer;
    float lastAlertTime = -100f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (vision == null) vision = GetComponent<GuardVision>();

        stepsSource = CreateSource(stepsLoop, true);
        alertSource = CreateSource(alertClip, false);
    }

    void Start()
    {
        // Kamera ile muhafız arasındaki z farkı (2D'de genelde 10) mesafeye eklenir.
        float z = Camera.main != null ? Mathf.Abs(Camera.main.transform.position.z - transform.position.z) : 0f;
        ApplyDistances(stepsSource, z);
        ApplyDistances(alertSource, z);
    }

    void Update()
    {
        // Adım sesi: hareket ediyorsa aç, duruyorsa kıs.
        bool moving = rb.linearVelocity.sqrMagnitude > 0.05f && GameStateManager.IsPlaying;
        float target = moving ? stepsVolume : 0f;
        stepsSource.volume = Mathf.MoveTowards(stepsSource.volume, target, 4f * Time.unscaledDeltaTime);
        if (stepsSource.volume > 0f && !stepsSource.isPlaying) stepsSource.Play();
        if (stepsSource.volume == 0f && stepsSource.isPlaying) stepsSource.Pause();

        // Uyarı sesi: görüş "görmüyor -> görüyor" değiştiği anda.
        bool sees = vision != null && vision.CanSeePlayer;
        if (sees && !sawPlayer && Time.time - lastAlertTime > alertCooldown)
        {
            alertSource.Play();
            lastAlertTime = Time.time;
        }
        sawPlayer = sees;
    }

    AudioSource CreateSource(AudioClip clip, bool loop)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.playOnAwake = false;
        s.spatialBlend = 1f;               // tamamen 3D
        s.rolloffMode = AudioRolloffMode.Linear;
        s.dopplerLevel = 0f;
        s.volume = loop ? 0f : 1f;
        return s;
    }

    void ApplyDistances(AudioSource s, float z)
    {
        s.minDistance = Mathf.Sqrt(z * z + fullVolumeDistance * fullVolumeDistance);
        s.maxDistance = Mathf.Sqrt(z * z + silentDistance * silentDistance);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, fullVolumeDistance);
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, silentDistance);
    }
}
