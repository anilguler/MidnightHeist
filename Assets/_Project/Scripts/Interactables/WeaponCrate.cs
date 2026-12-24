using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Silah kutusu. Oyuncu yanındayken E (gamepad A) ile açılır; açmak openTime sürer ve
/// küçük bir ses çıkarır (yakındaki muhafız duyabilir). Açılınca oyuncuya tabanca ve mermi verir.
/// Collider'lar: biri katı (kutunun kendisi), biri büyük Is Trigger (etkileşim alanı).
/// </summary>
public class WeaponCrate : MonoBehaviour
{
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] Color openedTint = new Color(0.45f, 0.45f, 0.45f);
    [SerializeField] GameObject glow;
    [SerializeField] int pistolAmmo = 6;
    [SerializeField] float openTime = 1f;
    [SerializeField] float openNoise = 2f;
    [SerializeField] AudioClip openSfx;

    InputAction interactAction;
    PlayerWeapons nearby;
    bool opened;
    bool opening;
    float timer;

    void Awake()
    {
        interactAction = new InputAction("Interact", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonSouth");
    }

    void OnEnable() => interactAction.Enable();
    void OnDisable() => interactAction.Disable();

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerWeapons weapons = other.GetComponentInParent<PlayerWeapons>();
        if (weapons == null) return;
        nearby = weapons;
        if (!opened) GameEvents.RaiseMessage("Press E to open the crate");
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerWeapons>() == null) return;
        nearby = null;
        if (opening)
        {
            opening = false;
            GameEvents.RaiseMessage("Stopped opening.");
        }
    }

    void Update()
    {
        if (opened || nearby == null || !GameStateManager.IsPlaying) return;

        if (!opening && interactAction.WasPressedThisFrame())
        {
            opening = true;
            timer = 0f;
            GameEvents.RaiseMessage("Opening...");
            GameEvents.RaiseNoise(nearby.transform.position, openNoise, gameObject);   // ses oyuncunun yerinden: muhafız kutunun içine değil oyuncuya gelir
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(openSfx);
        }

        if (!opening) return;

        timer += Time.deltaTime;
        if (timer >= openTime) Open();
    }

    void Open()
    {
        opened = true;
        opening = false;
        if (sprite != null) sprite.color = openedTint;
        if (glow != null) glow.SetActive(false);
        nearby.GivePistol(pistolAmmo);
    }
}
