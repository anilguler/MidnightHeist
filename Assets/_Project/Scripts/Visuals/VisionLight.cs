using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Muhafızın görüş konisini oyunda el feneri ışığı olarak gösterir.
/// Açı ve menzil GuardStats'tan okunur, yani ışık her zaman gerçek görüş alanıyla aynıdır.
/// Görüş bileşeni kapalıysa (ör. uyuyan bekçi) fener de söner; oyuncuyu görünce kırmızıya döner.
/// Yapay zekâ mantığı içermez, sadece GuardVision'ı okur.
/// </summary>
[RequireComponent(typeof(Light2D))]
public class VisionLight : MonoBehaviour
{
    [SerializeField] GuardVision vision;
    [SerializeField] GuardStats stats;
    [SerializeField] Color normalColor = new Color(1f, 0.92f, 0.6f);
    [SerializeField] Color alertColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField] float intensity = 1.2f;
    [SerializeField] float colorChangeSpeed = 8f;

    Light2D light2D;

    void Awake()
    {
        light2D = GetComponent<Light2D>();
    }

    void LateUpdate()
    {
        bool on = vision != null && vision.enabled;
        light2D.enabled = on;
        if (!on) return;

        if (stats != null)
        {
            light2D.pointLightOuterRadius = stats.viewDistance;
            light2D.pointLightInnerRadius = stats.viewDistance * 0.25f;
            light2D.pointLightOuterAngle = stats.viewAngle;
            light2D.pointLightInnerAngle = stats.viewAngle * 0.8f;
        }

        Color target = vision.CanSeePlayer ? alertColor : normalColor;
        light2D.color = Color.Lerp(light2D.color, target, colorChangeSpeed * Time.deltaTime);
        light2D.intensity = intensity;
    }
}
