using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Top-down hareket: WASD / ok tuşları / gamepad sol çubuk.
/// Shift veya sol tetik = Run, Ctrl / C veya gamepad B = Sneak.
/// Hız ivmelenme ile değişir (game feel) ve her adım moda göre gürültü üretir.
/// Girdi Update'te okunur, hareket FixedUpdate'te uygulanır (Hafta 3 kuralı).
///
/// Player nesnesi: Rigidbody2D (Gravity Scale 0, Freeze Rotation Z, Interpolate) + Collider2D.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] PlayerStats stats;

    [Header("Görsel (isteğe bağlı)")]
    [Tooltip("Sprite'ı hareket yönüne döndürmek için. Boşsa dönmez.")]
    [SerializeField] Transform visual;
    [Tooltip("Sprite yukarı bakıyorsa -90, sağa bakıyorsa 0 dene.")]
    [SerializeField] float visualAngleOffset = 0f;

    Rigidbody2D rb;
    InputAction moveAction;
    InputAction runAction;
    InputAction sneakAction;

    Vector2 moveInput;
    float stepTimer;

    public MoveMode Mode { get; private set; } = MoveMode.Walk;
    public Vector2 Facing { get; private set; } = Vector2.down;
    public bool IsMoving => rb != null && rb.linearVelocity.sqrMagnitude > 0.05f;
    public float CurrentNoiseRadius => stats.GetNoise(Mode);

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");

        runAction = new InputAction("Run", InputActionType.Button);
        runAction.AddBinding("<Keyboard>/leftShift");
        runAction.AddBinding("<Gamepad>/leftTrigger");

        sneakAction = new InputAction("Sneak", InputActionType.Button);
        sneakAction.AddBinding("<Keyboard>/leftCtrl");
        sneakAction.AddBinding("<Keyboard>/c");
        sneakAction.AddBinding("<Gamepad>/buttonEast");
    }

    void OnEnable()
    {
        moveAction.Enable();
        runAction.Enable();
        sneakAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        runAction.Disable();
        sneakAction.Disable();
    }

    void Update()
    {
        if (!GameStateManager.IsPlaying)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = moveAction.ReadValue<Vector2>();

        // Sneak, Run'dan önceliklidir.
        if (sneakAction.IsPressed()) Mode = MoveMode.Sneak;
        else if (runAction.IsPressed()) Mode = MoveMode.Run;
        else Mode = MoveMode.Walk;

        if (moveInput.sqrMagnitude > 0.01f)
        {
            Facing = moveInput.normalized;
            RotateVisual();
        }

        EmitFootsteps();
    }

    void FixedUpdate()
    {
        // Hedef hıza ivmelenme ile yaklaş. Tuş bırakılınca deceleration devreye girer.
        Vector2 target = Vector2.ClampMagnitude(moveInput, 1f) * stats.GetSpeed(Mode);
        float rate = moveInput.sqrMagnitude > 0.0001f ? stats.acceleration : stats.deceleration;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, target, rate * Time.fixedDeltaTime);
    }

    void EmitFootsteps()
    {
        if (!IsMoving)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f) return;

        stepTimer = stats.GetStepInterval(Mode);
        // Cam kırıkları gibi gürültülü zeminde ses yarıçapı katlanır (sneak hariç)
        float noise = stats.GetNoise(Mode) * NoisyFloor.Multiplier(transform.position, Mode);
        GameEvents.RaiseNoise(transform.position, noise, gameObject);
        GameEvents.RaiseFootstep(Mode);
    }

    void RotateVisual()
    {
        if (visual == null) return;
        float angle = Mathf.Atan2(Facing.y, Facing.x) * Mathf.Rad2Deg + visualAngleOffset;
        visual.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
