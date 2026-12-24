using UnityEngine;

/// <summary>
/// Oyuncuyu yumuşakça takip eden kamera + screen shake (GameEvents.ShakeRequested).
/// Takip LateUpdate'te yapılır: oyuncu hareket ettikten sonra kamera ona bakar (Hafta 4).
/// Ana kameraya (Main Camera) ekle ve Target'a oyuncuyu ata.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float smoothTime = 0.15f;

    [Header("Screen shake")]
    [SerializeField] float shakeDuration = 0.25f;
    [SerializeField] float maxShakeOffset = 0.5f;

    Vector3 basePosition;
    Vector3 velocity;
    float shakeTimer;
    float shakeMagnitude;

    void Start()
    {
        basePosition = transform.position;
    }

    void OnEnable() => GameEvents.ShakeRequested += OnShake;
    void OnDisable() => GameEvents.ShakeRequested -= OnShake;

    void OnShake(float magnitude)
    {
        shakeMagnitude = Mathf.Clamp01(magnitude) * maxShakeOffset;
        shakeTimer = shakeDuration;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 goal = new Vector3(target.position.x, target.position.y, basePosition.z);
        basePosition = Vector3.SmoothDamp(basePosition, goal, ref velocity, smoothTime);

        Vector3 offset = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float fade = Mathf.Clamp01(shakeTimer / shakeDuration);
            offset = (Vector3)(Random.insideUnitCircle * shakeMagnitude * fade);
        }

        transform.position = basePosition + offset;
    }
}
