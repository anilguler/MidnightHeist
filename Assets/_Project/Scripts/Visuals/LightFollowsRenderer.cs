using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Işığı bir SpriteRenderer'ın görünürlüğüne bağlar (ör. lazer ışını sönünce kırmızı parıltı da söner).
/// </summary>
[RequireComponent(typeof(Light2D))]
public class LightFollowsRenderer : MonoBehaviour
{
    [SerializeField] Renderer target;

    Light2D light2D;

    void Awake()
    {
        light2D = GetComponent<Light2D>();
    }

    void LateUpdate()
    {
        if (target != null) light2D.enabled = target.enabled;
    }
}
