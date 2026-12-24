using UnityEngine;

/// <summary>
/// Animator parametrelerini sürer. Animator Controller'da şu parametreleri oluştur:
///   Speed (Float), IsSneaking (Bool), Hit (Trigger)
/// Eksik parametre varsa hata vermez, sadece o parametreyi atlar.
/// Önerilen state'ler: Idle, Walk, Sneak, Hit.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerMovement))]
public class PlayerAnimationDriver : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] PlayerHealth health;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int SneakHash = Animator.StringToHash("IsSneaking");
    static readonly int HitHash = Animator.StringToHash("Hit");

    Rigidbody2D rb;
    PlayerMovement movement;
    bool hasSpeed, hasSneak, hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();

        if (animator == null) return;
        foreach (var p in animator.parameters)
        {
            if (p.nameHash == SpeedHash) hasSpeed = true;
            else if (p.nameHash == SneakHash) hasSneak = true;
            else if (p.nameHash == HitHash) hasHit = true;
        }
    }

    void OnEnable()
    {
        if (health != null) health.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        if (health != null) health.Damaged -= OnDamaged;
    }

    void Update()
    {
        if (animator == null) return;
        if (hasSpeed) animator.SetFloat(SpeedHash, rb.linearVelocity.magnitude);
        if (hasSneak) animator.SetBool(SneakHash, movement.Mode == MoveMode.Sneak);
    }

    void OnDamaged()
    {
        if (animator != null && hasHit) animator.SetTrigger(HitHash);
    }
}
