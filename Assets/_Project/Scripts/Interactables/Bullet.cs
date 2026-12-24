using UnityEngine;

/// <summary>
/// Menzilli muhafızın mermisi. Prefab: SpriteRenderer + Collider2D (Is Trigger) + Rigidbody2D + bu script.
/// Rigidbody2D'yi Kinematic yap, Gravity Scale 0. Muhafız Fire(direction) ile ateşler.
/// Hit Mask: duvar ve oyuncu layer'larını seç.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [SerializeField] float speed = 9f;
    [SerializeField] int damage = 1;
    [SerializeField] float lifetime = 3f;
    [SerializeField] LayerMask hitMask;
    [SerializeField] GameObject hitEffectPrefab;

    Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        Destroy(gameObject, lifetime);
    }

    /// <summary>Mermiyi verilen yöne fırlatır ve sprite'ı o yöne döndürür.</summary>
    public void Fire(Vector2 direction)
    {
        Vector2 dir = direction.normalized;
        rb.linearVelocity = dir * speed;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;   // duman bulutu Wall layer'ında ama katı değil: mermi içinden geçer
        if (((1 << other.gameObject.layer) & hitMask) == 0) return;

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null) damageable.TakeDamage(damage);

        if (hitEffectPrefab != null) Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
