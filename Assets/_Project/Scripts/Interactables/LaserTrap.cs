using UnityEngine;

/// <summary>
/// Açılıp kapanan lazer tuzağı. Collider2D (Is Trigger) + isteğe bağlı ışın sprite'ı.
/// Oyuncu lazere değerse hasar alır ve büyük bir gürültü (alarm) yayınlanır;
/// muhafızlar bu Noise event'ini kendi AI'ları ile değerlendirir.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LaserTrap : MonoBehaviour, IPowered
{
    [Header("Zamanlama")]
    [SerializeField] bool alwaysOn;
    [SerializeField] float onTime = 2f;
    [SerializeField] float offTime = 1.5f;
    [Tooltip("Birden çok lazer aynı anda yanıp sönmesin diye başlangıç gecikmesi.")]
    [SerializeField] float startOffset = 0f;

    [Header("Etki")]
    [SerializeField] int damage = 1;
    [SerializeField] float alarmRadius = 8f;
    [SerializeField] float retriggerCooldown = 1.5f;

    [Header("Görsel")]
    [SerializeField] SpriteRenderer beam;
    [SerializeField] AudioClip alarmSfx;

    Collider2D zone;
    bool active;
    bool powered = true;
    float timer;
    float nextTrigger;

    void Awake()
    {
        zone = GetComponent<Collider2D>();
    }

    void Start()
    {
        SetActive(true);
        timer = onTime + startOffset;
    }

    void Update()
    {
        if (!powered || alwaysOn) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        SetActive(!active);
        timer = active ? onTime : offTime;
    }

    /// <summary>Sigorta kutusu kapatınca lazer tamamen söner; açılınca kaldığı yerden devam eder.</summary>
    public void SetPowered(bool on)
    {
        powered = on;
        SetActive(on);
        timer = onTime;
    }

    void SetActive(bool value)
    {
        active = value;
        zone.enabled = value;
        if (beam != null) beam.enabled = value;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!active || Time.time < nextTrigger) return;

        // Sadece oyuncu: muhafızlar da IDamageable ama lazerler onlara işlemez.
        var damageable = other.GetComponentInParent<PlayerHealth>();
        if (damageable == null) return;

        nextTrigger = Time.time + retriggerCooldown;
        damageable.TakeDamage(damage);
        GameEvents.RaiseNoise(transform.position, alarmRadius, gameObject);
        GameEvents.RaiseMessage("Laser tripped! Guards are alerted.");
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(alarmSfx);
    }
}
