
using UnityEngine;
using System.Collections.Generic;

public enum SleeperState { Sleep, Wake, Investigate, Chase, Return }

[RequireComponent(typeof(Rigidbody2D))]
public class SleeperBrain : MonoBehaviour
{
    [SerializeField] GridPathfinder pathfinder;
    [SerializeField] PlayerHealth playerHealth;
    [SerializeField] GuardStats stats;
    [SerializeField] GuardVision vision;
    [SerializeField] GuardHearing hearing;
    [SerializeField] Transform player;
    [SerializeField] Transform visual;
    [SerializeField] GameObject sleepIcon;

    Rigidbody2D rb;
    SleeperState state;

    Vector2 bedPosition;
    Vector2 noisePosition;
    List<Vector2> path;
    int pathIndex;
    float timer;
    float alert;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        bedPosition = rb.position;
        ChangeState(SleeperState.Sleep);
    }

    void ChangeState(SleeperState newState)
    {
        state = newState;
        timer = 0f;

        vision.enabled = state != SleeperState.Sleep;

        if (sleepIcon != null)
            sleepIcon.SetActive(state == SleeperState.Sleep);

        Debug.Log("Sleeper state: " + state);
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
            case SleeperState.Sleep:       UpdateSleep();       break;
            case SleeperState.Wake:        UpdateWake();        break;
            case SleeperState.Investigate: UpdateInvestigate(); break;
            case SleeperState.Chase:       UpdateChase();       break;
            case SleeperState.Return:      UpdateReturn();      break;
        }

        alert = Mathf.MoveTowards(alert, GetAlertTarget(), stats.alertChangeSpeed * Time.fixedDeltaTime);
        GameEvents.RaiseAlertChanged(alert);
    }

    // ---------------- durumlar

    void UpdateSleep()
    {
        rb.linearVelocity = Vector2.zero;

        if (hearing.HeardNoise)
        {
            noisePosition = hearing.NoisePosition;
            hearing.ClearNoise();
            ChangeState(SleeperState.Wake);
        }
    }

    void UpdateWake()
    {
    rb.linearVelocity = Vector2.zero;
    Face(noisePosition - rb.position);

    timer += Time.fixedDeltaTime;

    if (timer < stats.wakeTime)
        return;

    if (vision.CanSeePlayer)
        ChangeState(SleeperState.Chase);
    else
        GoTo(noisePosition, SleeperState.Investigate);
    }

    void UpdateInvestigate()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(SleeperState.Chase);
            return;
        }

        if (hearing.HeardNoise)
        {
            noisePosition = hearing.NoisePosition;
            hearing.ClearNoise();
            GoTo(noisePosition, SleeperState.Investigate);
            return;
        }

        if (!FollowPath(stats.investigateSpeed))
            return;

        timer += Time.fixedDeltaTime;

        if (timer >= stats.searchTime)
            GoTo(bedPosition, SleeperState.Return);
    }

    void UpdateChase()
    {
        if (!vision.CanSeePlayer)
        {
            GoTo(vision.LastKnownPosition, SleeperState.Investigate);
            return;
        }

        Vector2 direction = ((Vector2)player.position - rb.position).normalized;
        rb.linearVelocity = direction * stats.chaseSpeed;
        Face(direction);

        if (Vector2.Distance(rb.position, player.position) <= stats.catchDistance)
        {
            rb.linearVelocity = Vector2.zero;
            playerHealth.Caught();
        }
    }

    void UpdateReturn()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(SleeperState.Chase);
            return;
        }

        if (hearing.HeardNoise)
        {
            noisePosition = hearing.NoisePosition;
            hearing.ClearNoise();
            GoTo(noisePosition, SleeperState.Investigate);
            return;
        }

        if (FollowPath(stats.patrolSpeed))
            ChangeState(SleeperState.Sleep);
    }

    // ---------------- yardımcılar

    void GoTo(Vector2 target, SleeperState next)
    {
        path = pathfinder.FindPath(rb.position, target);
        pathIndex = 0;
        ChangeState(next);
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

    float GetAlertTarget()
    {
        switch (state)
        {
            case SleeperState.Chase:       return 1f;
            case SleeperState.Wake:
            case SleeperState.Investigate: return 0.4f;
            case SleeperState.Return:      return 0.2f;
            default:                       return 0f;
        }
    }
}
