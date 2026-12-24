using UnityEngine;

/// <summary>
/// Köpeğin havlaması (sadece mekanik; ne zaman havlayacağına DogBrain karar verir).
/// Bark(): 3D havlama sesi çalar, büyük bir Noise yayınlar (muhafızlar gelir) ve
/// yakındaki dolapta saklanan oyuncuyu dışarı çıkarır. Köpeğe zarar verilemez: IDamageable
/// mermiyi karşılar ama can düşürmez, oyuncuya eti hatırlatır.
/// </summary>
public class DogBark : MonoBehaviour, IDamageable
{
    [SerializeField] AudioClip barkSfx;
    [SerializeField] float noiseRadius = 10f;
    [SerializeField] float cooldown = 2.5f;
    [SerializeField] float lockerRadius = 2.2f;

    AudioSource source;
    float nextBark;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.dopplerLevel = 0f;
        source.minDistance = 11f;    // kamera z = -10'da: yakındayken tam ses
        source.maxDistance = 22f;
    }

    /// <summary>Bekleme süresi dolduysa havlar.</summary>
    public void Bark()
    {
        if (Time.time < nextBark) return;
        nextBark = Time.time + cooldown;

        if (barkSfx != null) source.PlayOneShot(barkSfx);
        GameEvents.RaiseNoise(transform.position, noiseRadius, gameObject);

        HidingSpot spot = HidingSpot.Current;
        if (spot != null && Vector2.Distance(transform.position, spot.transform.position) <= lockerRadius)
            spot.Expel("The dog sniffed you out!");
    }

    public void TakeDamage(int amount)
    {
        Bark();
        GameEvents.RaiseMessage("Leave the dog alone! Throw meat [R] instead.");
    }
}
