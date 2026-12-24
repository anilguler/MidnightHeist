
using UnityEngine;
using System.Collections.Generic;

public enum DogState { Patrol, Track, Chase, Eat, Return }

[RequireComponent(typeof(Rigidbody2D))]
public class DogBrain : MonoBehaviour
{
    [SerializeField] GridPathfinder pathfinder;
    [SerializeField] PlayerHealth playerHealth;
    [SerializeField] GuardStats stats;
    [SerializeField] GuardPatrol patrol;
    [SerializeField] GuardVision vision;
    [SerializeField] DogNose nose;
    [SerializeField] DogBark bark;
    [SerializeField] Transform player;
    [SerializeField] Transform visual;

    Rigidbody2D rb;
    DogState state;
    Vector2 goal;
    List<Vector2> path;
    int pathIndex;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        ChangeState(DogState.Patrol);
    }

    void ChangeState(DogState newState)
    {
        state = newState;

        patrol.enabled = (state == DogState.Patrol);

        if (state == DogState.Chase)
            bark.Bark();

        Debug.Log("Dog state: " + state);
    }

    void FixedUpdate()
    {
        if (!GameStateManager.IsPlaying)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // Et her şeyden önce gelir
        if (nose.Meat != null && state != DogState.Eat)
            GoTo(nose.Meat.Position, DogState.Eat);

        switch (state)
        {
            case DogState.Patrol:
                UpdatePatrol();
                break;

            case DogState.Track:
                UpdateTrack();
                break;

            case DogState.Chase:
                UpdateChase();
                break;

            case DogState.Eat:
                UpdateEat();
                break;

            case DogState.Return:
                UpdateReturn();
                break;
        }
    }

    void UpdatePatrol()
    {
        if (vision.CanSeePlayer)
            ChangeState(DogState.Chase);

        else if (nose.SmellsPlayer)
            GoTo(nose.ScentPosition, DogState.Track);
    }

    void UpdateTrack()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(DogState.Chase);
            return;
        }

        if (!nose.SmellsPlayer)
        {
            GoTo(patrol.CurrentWaypoint, DogState.Return);
            return;
        }

        // Daha taze koku bulunduysa yolu yenile
        if (Vector2.Distance(goal, nose.ScentPosition) > 0.5f)
            SetPath(nose.ScentPosition);

        if (FollowPath(stats.investigateSpeed))
            bark.Bark();
    }

    void UpdateChase()
    {
        if (!vision.CanSeePlayer)
        {
            GoTo(vision.LastKnownPosition, DogState.Track);
            return;
        }

        Vector2 toPlayer = (Vector2)player.position - rb.position;

        rb.linearVelocity = toPlayer.normalized * stats.chaseSpeed;

        Face(toPlayer);

        if (toPlayer.magnitude <= stats.catchDistance)
        {
            rb.linearVelocity = Vector2.zero;
            playerHealth.TakeDamage(1);
        }
    }

    void UpdateEat()
    {
        if (nose.Meat == null)
        {
            GoTo(patrol.CurrentWaypoint, DogState.Return);
            return;
        }

        if (Vector2.Distance(goal, nose.Meat.Position) > 0.5f)
            SetPath(nose.Meat.Position);

        if (FollowPath(stats.chaseSpeed) &&
            Vector2.Distance(rb.position, goal) < 1f)
        {
            nose.Meat.Eat(Time.fixedDeltaTime);
        }
    }

    void UpdateReturn()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(DogState.Chase);
            return;
        }

        if (nose.SmellsPlayer)
        {
            GoTo(nose.ScentPosition, DogState.Track);
            return;
        }

        if (FollowPath(stats.patrolSpeed))
            ChangeState(DogState.Patrol);
    }

    void GoTo(Vector2 target, DogState next)
    {
        SetPath(target);
        ChangeState(next);
    }

    void SetPath(Vector2 target)
    {
        goal = target;

        path = pathfinder.FindPath(rb.position, target);

        // Köpeğin kendi hücresini atla
        pathIndex = (path != null && path.Count > 1) ? 1 : 0;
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

    void Face(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        visual.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
