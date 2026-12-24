using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Oyuncunun sahra malzemeleri: G = duman bombası, R = et (köpek için yem).
/// Fare konumuna, gamepad'de bakış yönüne atılır. Sayılar değişince GadgetsChanged yayınlanır.
/// </summary>
public class PlayerGadgets : MonoBehaviour
{
    [SerializeField] PlayerMovement movement;
    [SerializeField] LayerMask wallMask;
    [SerializeField] float throwRange = 6f;
    [SerializeField] float throwTime = 0.35f;
    [SerializeField] int startSmoke = 1;
    [SerializeField] int startMeat = 1;

    [Header("Görsel ve ses")]
    [SerializeField] Sprite smokeBombSprite;
    [SerializeField] Sprite smokePuffSprite;
    [SerializeField] Sprite meatSprite;
    [SerializeField] AudioClip throwSfx;
    [SerializeField] AudioClip smokeSfx;

    public int Smoke { get; private set; }
    public int MeatCount { get; private set; }

    InputAction smokeAction, meatAction;
    Camera cam;

    void Awake()
    {
        smokeAction = new InputAction("Smoke", InputActionType.Button);
        smokeAction.AddBinding("<Keyboard>/g");
        smokeAction.AddBinding("<Gamepad>/dpad/left");

        meatAction = new InputAction("Meat", InputActionType.Button);
        meatAction.AddBinding("<Keyboard>/r");
        meatAction.AddBinding("<Gamepad>/dpad/right");
    }

    void OnEnable()
    {
        smokeAction.performed += OnSmoke;
        meatAction.performed += OnMeat;
        smokeAction.Enable();
        meatAction.Enable();
    }

    void OnDisable()
    {
        smokeAction.performed -= OnSmoke;
        meatAction.performed -= OnMeat;
        smokeAction.Disable();
        meatAction.Disable();
    }

    void Start()
    {
        cam = Camera.main;
        Smoke = startSmoke;
        MeatCount = startMeat;
        Announce();
    }

    public void GiveSmoke(int amount)
    {
        Smoke += amount;
        GameEvents.RaiseMessage("Smoke bomb! [G] blinds guards and cameras.");
        Announce();
    }

    public void GiveMeat(int amount)
    {
        MeatCount += amount;
        GameEvents.RaiseMessage("Meat! [R] throw it to distract the dog.");
        Announce();
    }

    void OnSmoke(InputAction.CallbackContext ctx)
    {
        if (!GameStateManager.IsPlaying) return;
        if (Smoke <= 0) { GameEvents.RaiseMessage("No smoke bombs left."); return; }
        Smoke--;
        Announce();
        StartCoroutine(Throw(smokeBombSprite, TargetPoint(ctx), true));
    }

    void OnMeat(InputAction.CallbackContext ctx)
    {
        if (!GameStateManager.IsPlaying) return;
        if (MeatCount <= 0) { GameEvents.RaiseMessage("No meat left."); return; }
        MeatCount--;
        Announce();
        StartCoroutine(Throw(meatSprite, TargetPoint(ctx), false));
    }

    Vector2 TargetPoint(InputAction.CallbackContext ctx)
    {
        Vector2 origin = transform.position;
        Vector2 direction = movement.Facing;
        float distance = throwRange * 0.6f;

        if (!(ctx.control.device is Gamepad) && Mouse.current != null && cam != null)
        {
            Vector2 screen = Mouse.current.position.ReadValue();
            Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            Vector2 toMouse = world - origin;
            if (toMouse.sqrMagnitude > 0.01f)
            {
                direction = toMouse.normalized;
                distance = Mathf.Min(toMouse.magnitude, throwRange);
            }
        }

        return origin + direction * ThrowUtil.ClampToWall(origin, direction, distance, wallMask);
    }

    IEnumerator Throw(Sprite sprite, Vector2 target, bool isSmoke)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(throwSfx);

        GameObject item = new GameObject(isSmoke ? "SmokeBomb" : "Meat");
        SpriteRenderer sr = item.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 6;

        Vector2 from = transform.position;
        for (float t = 0f; t < throwTime; t += Time.deltaTime)
        {
            item.transform.position = Vector2.Lerp(from, target, t / throwTime);
            item.transform.Rotate(0f, 0f, 540f * Time.deltaTime);
            yield return null;
        }
        item.transform.position = target;

        if (isSmoke)
        {
            Destroy(item);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(smokeSfx);
            SmokeCloud.Spawn(target, smokePuffSprite);
        }
        else
        {
            sr.sortingOrder = 3;
            item.AddComponent<MeatBait>();
        }
    }

    void Announce() => GameEvents.RaiseGadgetsChanged(Smoke, MeatCount);
}
