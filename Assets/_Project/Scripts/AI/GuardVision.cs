
using UnityEngine;

public class GuardVision : MonoBehaviour
{
    [SerializeField] GuardStats stats;
    [SerializeField] Transform player;
    [SerializeField] Transform visual;
    [SerializeField] LayerMask obstacleMask;

    public bool CanSeePlayer { get; private set; }
    public Vector2 LastKnownPosition { get; private set; }

    void Update()
    {
        CanSeePlayer = CheckSight();

        if (CanSeePlayer)
            LastKnownPosition = player.position;
        CheckBodies();
    }

    void OnDrawGizmosSelected()
    {
        if (stats == null || visual == null) return;

        Gizmos.color = CanSeePlayer ? Color.red : Color.yellow;

        float half = stats.viewAngle / 2f;
        Vector3 origin = transform.position;

        Vector3 left = Quaternion.Euler(0f, 0f, half) * visual.right * stats.viewDistance;
        Vector3 right = Quaternion.Euler(0f, 0f, -half) * visual.right * stats.viewDistance;

        Gizmos.DrawLine(origin, origin + left);
        Gizmos.DrawLine(origin, origin + right);
        Gizmos.DrawLine(origin + left, origin + right);
    }

bool CanSee(Vector2 target)
{
    Vector2 toTarget = target - (Vector2)transform.position;
    float distance = toTarget.magnitude;

    if (distance > stats.viewDistance) return false;
    if (Vector2.Angle(visual.right, toTarget) > stats.viewAngle / 2f) return false;

    RaycastHit2D hit = Physics2D.Raycast(
        transform.position,
        toTarget.normalized,
        distance,
        obstacleMask
    );

    return hit.collider == null;
}

bool CheckSight() => CanSee(player.position);

public bool SawBody { get; private set; }
public Vector2 BodyPosition { get; private set; }

void CheckBodies()
{
    foreach (GuardBody body in GuardBody.All)
    {
        if (body.Discovered) continue;
        if (!CanSee(body.Position)) continue;

        SawBody = true;
        BodyPosition = body.Position;
        body.MarkDiscovered();

        GameEvents.RaiseBodyFound(body.Position);   // AlarmSystem tüm binaya duyurur
        return;
    }
}

public void ClearBody() => SawBody = false;

}
