using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Sigorta kutusu. Oyuncu yanındayken E ile gücü keser (useTime sürer). Kesince bağlı tüm cihazlar
/// (IPowered: lazerler, kameralar) kapanır, bağlı ışıklar söner. İşlem gürültülüdür: kutunun yerinde
/// bir ses yayınlar, yakındaki muhafız gelip bakar. Tek kullanımlık.
/// </summary>
public class FuseBox : MonoBehaviour
{
    [SerializeField] MonoBehaviour[] devices;      // IPowered olanlar
    [SerializeField] Light2D[] lightsToDim;
    [SerializeField] SpriteRenderer led;
    [SerializeField] float useTime = 1.2f;
    [SerializeField] float noiseRadius = 5f;
    [SerializeField] AudioClip powerDownSfx;

    InputAction interactAction;
    bool playerNear;
    bool used;
    bool working;
    float timer;

    void Awake()
    {
        interactAction = new InputAction("UseFuseBox", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonSouth");
    }

    void OnEnable() => interactAction.Enable();
    void OnDisable() => interactAction.Disable();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null) return;
        playerNear = true;
        if (!used) GameEvents.RaiseMessage("Press E to cut the power");
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null) return;
        playerNear = false;
        working = false;
    }

    void Update()
    {
        if (used || !playerNear || !GameStateManager.IsPlaying) return;

        if (!working && interactAction.WasPressedThisFrame())
        {
            working = true;
            timer = 0f;
            GameEvents.RaiseMessage("Cutting the power...");
        }
        if (!working) return;

        timer += Time.deltaTime;
        if (timer >= useTime) CutPower();
    }

    void CutPower()
    {
        used = true;
        working = false;

        foreach (MonoBehaviour mb in devices)
            if (mb is IPowered device) device.SetPowered(false);
        foreach (Light2D l in lightsToDim)
            if (l != null) l.enabled = false;

        if (led != null) led.color = new Color(0.9f, 0.15f, 0.1f);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(powerDownSfx);
        GameEvents.RaiseNoise(transform.position, noiseRadius, gameObject);
        GameEvents.RaiseMessage("Power cut! Lasers and cameras in the laser hall are offline.");
    }
}
