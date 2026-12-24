
using UnityEngine;

public class GuardHearing : MonoBehaviour
{
    public bool HeardNoise { get; private set; }
    public Vector2 NoisePosition { get; private set; }

    void OnEnable()
    {
        GameEvents.Noise += OnNoise;
    }

    void OnDisable()
    {
        GameEvents.Noise -= OnNoise;
    }

    void OnNoise(Vector2 position, float radius, GameObject source)
    {
        if (source == gameObject) return;

        float distance = Vector2.Distance(transform.position, position);

        if (distance <= radius)
        {
            HeardNoise = true;
            NoisePosition = position;
        }
    }

    public void ClearNoise()
    {
        HeardNoise = false;
    }
}
