using UnityEngine;

/// <summary>
/// Muhafız oyuncuyu gördüğü sürece kafasının üstünde "!" gösterir (hafifçe zıplar).
/// Muhafızın kök nesnesine eklenir; ikon dönen Visual'ın değil kökün çocuğu olduğu için hep dik durur.
/// </summary>
public class AlertIcon : MonoBehaviour
{
    [SerializeField] GuardVision vision;
    [SerializeField] GameObject icon;
    [SerializeField] float bobHeight = 0.08f;
    [SerializeField] float bobSpeed = 10f;

    Vector3 baseLocalPos;

    void Start()
    {
        if (icon != null)
        {
            baseLocalPos = icon.transform.localPosition;
            icon.SetActive(false);
        }
    }

    void Update()
    {
        if (icon == null || vision == null) return;

        bool show = vision.enabled && vision.CanSeePlayer;
        if (icon.activeSelf != show) icon.SetActive(show);

        if (show)
            icon.transform.localPosition = baseLocalPos + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * bobSpeed)) * bobHeight;
    }
}
