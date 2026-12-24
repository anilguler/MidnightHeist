using UnityEngine;

/// <summary>
/// Lazeri iki nokta arasında gidip getirir (ping-pong). LaserTrap ile birlikte kullanılır:
/// lazer hem yanıp söner hem de hareket eder. Başlangıç konumundan direction yönünde distance kadar gider.
/// </summary>
public class LaserMover : MonoBehaviour
{
    [SerializeField] Vector2 direction = Vector2.right;
    [SerializeField] float distance = 5f;
    [SerializeField] float speed = 1.5f;

    Vector3 start;

    void Start()
    {
        start = transform.position;
    }

    void Update()
    {
        if (!GameStateManager.IsPlaying) return;
        float t = Mathf.PingPong(Time.time * speed, distance);
        transform.position = start + (Vector3)(direction.normalized * t);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 a = Application.isPlaying ? start : transform.position;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(a, a + (Vector3)(direction.normalized * distance));
    }
}
