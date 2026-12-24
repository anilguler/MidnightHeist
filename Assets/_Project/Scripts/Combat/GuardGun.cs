using UnityEngine;

/// <summary>
/// Muhafızın silahı (sadece silah mekaniği; ne zaman ateş edileceğine yapay zekâ karar verir).
/// TryFire(yön): bekleme süresi dolduysa mermi çıkarır, ses çalar ve yüksek bir Noise yayınlar
/// (silah sesi diğer muhafızları da oraya çeker). BeginAiming(): saldırıya başlarken çağrılır,
/// ilk atıştan önce kısa bir nişan alma gecikmesi verir ki oyuncu tepki verebilsin.
/// </summary>
public class GuardGun : MonoBehaviour
{
    [SerializeField] Bullet bulletPrefab;
    [SerializeField] Transform firePoint;
    [SerializeField] float fireCooldown = 0.9f;
    [SerializeField] float firstShotDelay = 0.5f;
    [SerializeField] float noiseRadius = 8f;
    [SerializeField] AudioClip shotSfx;

    float nextFireTime;

    /// <summary>Saldırıya yeni geçerken çağır: ilk atış firstShotDelay kadar gecikir.</summary>
    public void BeginAiming()
    {
        nextFireTime = Mathf.Max(nextFireTime, Time.time + firstShotDelay);
    }

    /// <summary>Ateş etmeye hazırsa verilen yöne mermi atar. Atış olduysa true döner.</summary>
    public bool TryFire(Vector2 direction)
    {
        if (bulletPrefab == null || Time.time < nextFireTime) return false;

        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        Bullet bullet = Instantiate(bulletPrefab, origin, Quaternion.identity);
        bullet.Fire(direction);

        nextFireTime = Time.time + fireCooldown;

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(shotSfx);
        GameEvents.RaiseNoise(transform.position, noiseRadius, gameObject);
        GameEvents.RaiseShake(0.08f);
        return true;
    }
}
