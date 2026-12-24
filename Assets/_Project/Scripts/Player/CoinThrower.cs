using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Para fırlatma: sağ fare tuşu (fare konumuna), Space veya gamepad West (bakış yönüne).
/// Para yere düşünce bir Noise event'i yayınlanır, muhafızlar oraya bakmaya gider.
/// Duvara çarparsa para duvarın önünde düşer.
/// </summary>
public class CoinThrower : MonoBehaviour
{
    [SerializeField] PlayerStats stats;
    [SerializeField] PlayerInventory inventory;
    [SerializeField] PlayerMovement movement;
    [SerializeField] Coin coinPrefab;
    [Tooltip("Parayı duvarda durdurmak için kontrol edilen layer'lar.")]
    [SerializeField] LayerMask wallMask;
    [SerializeField] AudioClip throwSfx;

    InputAction throwAction;
    Camera cam;

    void Awake()
    {
        throwAction = new InputAction("Throw", InputActionType.Button);
        throwAction.AddBinding("<Mouse>/rightButton");
        throwAction.AddBinding("<Keyboard>/space");
        throwAction.AddBinding("<Gamepad>/buttonWest");
    }

    void OnEnable()
    {
        throwAction.performed += OnThrowPerformed;
        throwAction.Enable();
    }

    void OnDisable()
    {
        throwAction.performed -= OnThrowPerformed;
        throwAction.Disable();
    }

    void Start()
    {
        cam = Camera.main;
    }

    void OnThrowPerformed(InputAction.CallbackContext ctx)
    {
        if (!GameStateManager.IsPlaying) return;
        if (!inventory.TryUseCoin())
        {
            GameEvents.RaiseMessage("No coins left!");
            return;
        }

        bool useMouse = ctx.control.device is Mouse;
        Vector2 origin = transform.position;
        Vector2 direction = movement.Facing;
        float distance = stats.throwRange;

        if (useMouse && cam != null)
        {
            Vector2 screen = Mouse.current.position.ReadValue();
            Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            Vector2 toMouse = world - origin;
            if (toMouse.sqrMagnitude > 0.01f)
            {
                direction = toMouse.normalized;
                distance = Mathf.Min(toMouse.magnitude, stats.throwRange);
            }
        }

        // Duvara çarparsa duvarın hemen önünde dur (duman gibi trigger'lar sayılmaz).
        distance = ThrowUtil.ClampToWall(origin, direction, distance, wallMask);

        Vector2 target = origin + direction * distance;

        Coin coin = Instantiate(coinPrefab, origin, Quaternion.identity);
        coin.Launch(target, stats.coinSpeed, stats.coinNoiseRadius);

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(throwSfx);
    }
}
