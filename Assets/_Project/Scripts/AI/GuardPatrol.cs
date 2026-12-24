
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class GuardPatrol : MonoBehaviour
{
    [SerializeField] GuardStats stats;
    [SerializeField] Transform[] waypoints;
    [SerializeField] Transform visual;

    Rigidbody2D rb;
    int index;
    float waitTimer;
    public Vector2 CurrentWaypoint => waypoints[index].position;     
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (!GameStateManager.IsPlaying || waypoints.Length == 0)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 target = waypoints[index].position;
        Vector2 toTarget = target - rb.position;

        if (toTarget.magnitude < stats.arriveDistance)
        {
            rb.linearVelocity = Vector2.zero;
            waitTimer += Time.fixedDeltaTime;

            if (waitTimer >= stats.waypointWaitTime)
            {
                index = (index + 1) % waypoints.Length;
                waitTimer = 0f;
            }

            return;
        }

        Vector2 direction = toTarget.normalized;
        rb.linearVelocity = direction * stats.patrolSpeed;

        if (visual != null)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            visual.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
