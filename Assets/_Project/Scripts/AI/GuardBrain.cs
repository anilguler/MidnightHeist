using UnityEngine;
using System.Collections.Generic;
public enum GuardState { Patrol, Investigate, Chase, Search, Attack, Return }


[RequireComponent(typeof(Rigidbody2D))]
public class GuardBrain : MonoBehaviour
{   [SerializeField] GridPathfinder pathfinder;
    [SerializeField] PlayerHealth playerHealth;
    [SerializeField] GuardStats stats;
    [SerializeField] GuardPatrol patrol;
    [SerializeField] GuardVision vision;
    [SerializeField] GuardHearing hearing;
    [SerializeField] Transform player;
    [SerializeField] Transform visual;
    [SerializeField] GuardGun gun;     // boşsa silahsız muhafız

    Rigidbody2D rb;
    GuardState state;

    Vector2 targetPosition;
    List<Vector2> path;
    int pathIndex;
    float searchTimer;
    float alert;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        ChangeState(GuardState.Patrol);
    }

    void ChangeState(GuardState newState)
    {
        state = newState;
        patrol.enabled = (state == GuardState.Patrol);

        if (newState == GuardState.Search)
            searchTimer = 0f;

        if (newState == GuardState.Chase)
            hearing.ClearNoise();
        if (newState == GuardState.Attack && gun != null)
            gun.BeginAiming();
        Debug.Log("Guard state: " + state);
    }

    void FixedUpdate()
    {
        if (!GameStateManager.IsPlaying)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        switch (state)
        {
            case GuardState.Patrol:
                UpdatePatrol();
                break;

            case GuardState.Chase:
                UpdateChase();
                break;

            case GuardState.Investigate:
                UpdateInvestigate();
                break;

            case GuardState.Search:
                UpdateSearch();
                break;
            case GuardState.Attack:
                UpdateAttack();
                break;
            case GuardState.Return:
                UpdateReturn();
                break;    
        }
    alert = Mathf.MoveTowards(
    alert,
    GetAlertTarget(),
    stats.alertChangeSpeed * Time.fixedDeltaTime
    );

    GameEvents.RaiseAlertChanged(alert);    
    }

    void UpdatePatrol()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(GuardState.Chase);
            return;
        }

        if (vision.SawBody)
        {
            vision.ClearBody();
            GoInvestigate(vision.BodyPosition);
            return;
        }

        if (hearing.HeardNoise)
            GoInvestigate(hearing.NoisePosition);
    }

    
void UpdateChase()
{
    if (!vision.CanSeePlayer)
    {
        GoInvestigate(vision.LastKnownPosition);
        return;
    }
    float range = Vector2.Distance(rb.position, player.position);

    if (gun != null && range <= stats.shootRange)
    {
    ChangeState(GuardState.Attack);
    return;
    }

    Vector2 direction = ((Vector2)player.position - rb.position).normalized;
    rb.linearVelocity = direction * stats.chaseSpeed;

    Face(direction);

    float distance = Vector2.Distance(rb.position, player.position);

    if (distance <= stats.catchDistance)
    {
        rb.linearVelocity = Vector2.zero;
        playerHealth.Caught();
    }
}


    
    void GoInvestigate(Vector2 position)
    {
    targetPosition = position;

    path = pathfinder.FindPath(rb.position, position);
    pathIndex = 0;

    hearing.ClearNoise();
    ChangeState(GuardState.Investigate);
}      


    bool MoveTo(Vector2 target, float speed)
    {
        Vector2 direction = target - rb.position;

        if (direction.magnitude < stats.arriveDistance)
        {
            rb.linearVelocity = Vector2.zero;
            return true;
        }

        rb.linearVelocity = direction.normalized * speed;
        Face(direction);

        return false;
    }


bool FollowPath(float speed)
{
    if (path == null || pathIndex >= path.Count)
    {
        rb.linearVelocity = Vector2.zero;
        return true;
    }

    if (MoveTo(path[pathIndex], speed))
        pathIndex++;

    return false;
}


    void UpdateInvestigate()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(GuardState.Chase);
            return;
        }

        if (hearing.HeardNoise)
        {
            GoInvestigate(hearing.NoisePosition);
            return;
        }

        if (FollowPath(stats.investigateSpeed))
        ChangeState(GuardState.Search);
    }

    void UpdateSearch()
    {
        rb.linearVelocity = Vector2.zero;

        if (vision.CanSeePlayer)
        {
            ChangeState(GuardState.Chase);
            return;
        }
        if (vision.SawBody)
{
       vision.ClearBody();
        GoInvestigate(vision.BodyPosition);
        return;
}

        if (hearing.HeardNoise)
        {
            GoInvestigate(hearing.NoisePosition);
            return;
        }

        searchTimer += Time.fixedDeltaTime;

        if (searchTimer >= stats.searchTime)
        {
            path = pathfinder.FindPath(rb.position, patrol.CurrentWaypoint);
            pathIndex = 0;
            ChangeState(GuardState.Return);
        }
    }

    void Face(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        visual.rotation = Quaternion.Euler(0f, 0f, angle);
    }


float GetAlertTarget()
{
    switch (state)
    {
        case GuardState.Chase:
            return 1f;

        case GuardState.Attack:
            return 1f;
        case GuardState.Investigate:
        case GuardState.Search:
            return 0.4f;
        case GuardState.Return:
            return 0.2f;
        default:
            return 0f;
    }
}
void UpdateAttack()
{
    rb.linearVelocity = Vector2.zero;

    if (!vision.CanSeePlayer)
    {
        GoInvestigate(vision.LastKnownPosition);
        return;
    }

    Vector2 direction = ((Vector2)player.position - rb.position).normalized;
    Face(direction);

    float range = Vector2.Distance(rb.position, player.position);

    if (range > stats.shootRange + 1f)
    {
        ChangeState(GuardState.Chase);
        return;
    }

    gun.TryFire(direction);
}
void UpdateReturn()
{
    if (vision.CanSeePlayer)
    {
        ChangeState(GuardState.Chase);
        return;
    }
    if (vision.SawBody)
    {
    vision.ClearBody();
    GoInvestigate(vision.BodyPosition);
    return;
    }

    if (hearing.HeardNoise)
    {
        GoInvestigate(hearing.NoisePosition);
        return;
    }

    if (FollowPath(stats.patrolSpeed))
        ChangeState(GuardState.Patrol);
}
}



