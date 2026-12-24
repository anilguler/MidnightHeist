using UnityEngine;

/// <summary>
/// Fırlatılan para. Hedefe uçar, varınca gürültü yayınlar ve kısa süre sonra yok olur.
/// Prefab: SpriteRenderer + bu script (collider gerekmez).
/// </summary>
public class Coin : MonoBehaviour
{
    [SerializeField] AudioClip landSfx;
    [SerializeField] float spinSpeed = 720f;
    [SerializeField] float destroyDelay = 0.6f;

    Vector2 target;
    float speed;
    float noiseRadius;
    bool flying;

    public void Launch(Vector2 targetPosition, float flySpeed, float radius)
    {
        target = targetPosition;
        speed = flySpeed;
        noiseRadius = radius;
        flying = true;
    }

    void Update()
    {
        if (!flying) return;

        transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        if (((Vector2)transform.position - target).sqrMagnitude < 0.01f) Land();
    }

    void Land()
    {
        flying = false;
        GameEvents.RaiseNoise(target, noiseRadius, gameObject);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(landSfx);
        Destroy(gameObject, destroyDelay);
    }
}
