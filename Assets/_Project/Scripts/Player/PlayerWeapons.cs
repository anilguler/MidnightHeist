using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Oyuncunun silahları: bıçak (başlangıçta var) ve tabanca (kutudan bulunur), isteğe bağlı susturucu.
///   Sol tık / F / gamepad sağ tetik : saldır
///   1 = bıçak, 2 = tabanca, Q / gamepad Y = değiştir
/// Bıçak: sessizdir, sadece muhafız oyuncuyu GÖRMÜYORKEN öldürür (arkadan/yandan, ya da uyurken).
/// Tabanca: susturucusuz atış büyük bir Noise yayınlar (muhafızlar sese koşar), susturucuyla küçük.
/// </summary>
public class PlayerWeapons : MonoBehaviour
{
    [SerializeField] PlayerMovement movement;
    [SerializeField] Transform visual;
    [SerializeField] Transform firePoint;

    [Header("Görünüm")]
    [SerializeField] Sprite knifeSprite;
    [SerializeField] Sprite pistolSprite;
    [SerializeField] Sprite silencedSprite;

    [Header("Bıçak")]
    [SerializeField] float knifeRange = 1.1f;
    [SerializeField] float knifeCooldown = 0.5f;
    [SerializeField] LayerMask enemyMask;
    [SerializeField] AudioClip knifeSfx;

    [Header("Tabanca")]
    [SerializeField] Bullet bulletPrefab;
    [SerializeField] float fireCooldown = 0.35f;
    [SerializeField] int maxAmmo = 12;
    [SerializeField] float loudNoise = 12f;
    [SerializeField] float silencedNoise = 2f;
    [SerializeField] AudioClip shotSfx;
    [SerializeField] AudioClip silencedShotSfx;
    [SerializeField] AudioClip emptySfx;
    [SerializeField] AudioClip pickupSfx;

    public WeaponType Current { get; private set; } = WeaponType.Knife;
    public bool HasPistol { get; private set; }
    public bool HasSilencer { get; private set; }
    public int Ammo { get; private set; }

    InputAction attackAction, knifeAction, pistolAction, switchAction;
    SpriteRenderer[] renderers;
    Camera cam;
    float nextAttackTime;

    void Awake()
    {
        attackAction = new InputAction("Attack", InputActionType.Button);
        attackAction.AddBinding("<Mouse>/leftButton");
        attackAction.AddBinding("<Keyboard>/f");
        attackAction.AddBinding("<Gamepad>/rightTrigger");

        knifeAction = new InputAction("Knife", InputActionType.Button, "<Keyboard>/1");
        pistolAction = new InputAction("Pistol", InputActionType.Button, "<Keyboard>/2");

        switchAction = new InputAction("SwitchWeapon", InputActionType.Button);
        switchAction.AddBinding("<Keyboard>/q");
        switchAction.AddBinding("<Gamepad>/buttonNorth");

        if (visual != null) renderers = visual.GetComponentsInChildren<SpriteRenderer>();
    }

    void OnEnable()
    {
        attackAction.performed += OnAttack;
        knifeAction.performed += OnKnifeKey;
        pistolAction.performed += OnPistolKey;
        switchAction.performed += OnSwitch;
        attackAction.Enable(); knifeAction.Enable(); pistolAction.Enable(); switchAction.Enable();
    }

    void OnDisable()
    {
        attackAction.performed -= OnAttack;
        knifeAction.performed -= OnKnifeKey;
        pistolAction.performed -= OnPistolKey;
        switchAction.performed -= OnSwitch;
        attackAction.Disable(); knifeAction.Disable(); pistolAction.Disable(); switchAction.Disable();
    }

    void Start()
    {
        cam = Camera.main;
        RefreshVisual();
        Announce();
    }

    // ---------------------------------------------------------------- toplama

    public void GivePistol(int ammo)
    {
        HasPistol = true;
        Ammo = Mathf.Min(maxAmmo, Ammo + ammo);
        Play(pickupSfx);
        GameEvents.RaiseMessage("Pistol found! [2] equip, Click shoot. Loud without a silencer!");
        Equip(WeaponType.Pistol);
    }

    public void GiveSilencer()
    {
        HasSilencer = true;
        Play(pickupSfx);
        GameEvents.RaiseMessage(HasPistol ? "Silencer attached. Shots are quiet now." : "Silencer found. Now find a pistol.");
        RefreshVisual();
        Announce();
    }

    // ---------------------------------------------------------------- girdi

    void OnKnifeKey(InputAction.CallbackContext _) => Equip(WeaponType.Knife);
    void OnPistolKey(InputAction.CallbackContext _) => Equip(WeaponType.Pistol);
    void OnSwitch(InputAction.CallbackContext _) => Equip(Current == WeaponType.Knife ? WeaponType.Pistol : WeaponType.Knife);

    void Equip(WeaponType weapon)
    {
        if (!GameStateManager.IsPlaying) return;
        if (weapon == WeaponType.Pistol && !HasPistol)
        {
            GameEvents.RaiseMessage("You have no pistol yet.");
            return;
        }
        Current = weapon;
        RefreshVisual();
        Announce();
    }

    void OnAttack(InputAction.CallbackContext ctx)
    {
        if (!GameStateManager.IsPlaying || Time.time < nextAttackTime) return;

        Vector2 aim = AimDirection(ctx);
        Face(aim);

        if (Current == WeaponType.Knife) Stab();
        else Shoot(aim);
    }

    // ---------------------------------------------------------------- bıçak

    void Stab()
    {
        nextAttackTime = Time.time + knifeCooldown;

        GuardHealth target = null;
        float best = float.MaxValue;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, knifeRange, enemyMask))
        {
            GuardHealth guard = hit.GetComponentInParent<GuardHealth>();
            if (guard == null || guard.IsDead) continue;
            float d = Vector2.Distance(transform.position, guard.transform.position);
            if (d < best) { best = d; target = guard; }
        }

        if (target == null) return;   // boşa sallandı, ses yok

        if (target.SeesPlayer)
        {
            GameEvents.RaiseMessage("He sees you! The knife only works when you are unnoticed.");
            return;
        }

        Face((Vector2)target.transform.position - (Vector2)transform.position);
        target.Kill();
        Play(knifeSfx);
        GameEvents.RaiseShake(0.08f);
    }

    // ---------------------------------------------------------------- tabanca

    void Shoot(Vector2 direction)
    {
        nextAttackTime = Time.time + fireCooldown;

        if (Ammo <= 0)
        {
            Play(emptySfx);
            GameEvents.RaiseMessage("Out of ammo.");
            return;
        }

        Ammo--;
        Vector3 origin = firePoint != null ? firePoint.position : transform.position;
        Bullet bullet = Instantiate(bulletPrefab, origin, Quaternion.identity);
        bullet.Fire(direction);

        float noise = HasSilencer ? silencedNoise : loudNoise;
        GameEvents.RaiseNoise(transform.position, noise, gameObject);
        GameEvents.RaiseShake(HasSilencer ? 0.05f : 0.15f);
        Play(HasSilencer ? silencedShotSfx : shotSfx);
        Announce();
    }

    // ---------------------------------------------------------------- yardımcılar

    Vector2 AimDirection(InputAction.CallbackContext ctx)
    {
        if (ctx.control.device is Mouse && cam != null)
        {
            Vector2 screen = Mouse.current.position.ReadValue();
            Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            Vector2 toMouse = world - (Vector2)transform.position;
            if (toMouse.sqrMagnitude > 0.01f) return toMouse.normalized;
        }
        return movement != null ? movement.Facing : Vector2.right;
    }

    void Face(Vector2 direction)
    {
        if (visual == null || direction.sqrMagnitude < 0.0001f) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        visual.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void RefreshVisual()
    {
        if (renderers == null) return;
        Sprite s = Current == WeaponType.Knife ? knifeSprite : (HasSilencer ? silencedSprite : pistolSprite);
        if (s == null) return;
        foreach (SpriteRenderer r in renderers) r.sprite = s;
    }

    void Announce() => GameEvents.RaiseWeaponChanged(Current, Ammo, HasPistol, HasSilencer);

    void Play(AudioClip clip)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(clip);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, knifeRange);
    }
}
