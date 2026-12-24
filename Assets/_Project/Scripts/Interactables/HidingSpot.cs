using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Saklanma dolabı. Yanındayken E ile içine girilir, tekrar E ile çıkılır.
/// Dolabın gövdesi "Wall" layer'ında katı bir collider'dır; oyuncu içindeyken muhafızın görme ışını
/// dolaba çarpar, bu yüzden görme koduna ekleme gerekmez. Bir muhafız ya da köpek bakarken girilemez.
/// Köpek kokudan bulabilir: yakında havlarsa (DogBark) oyuncu dışarı çıkar.
/// Kök nesne: Is Trigger alan + bu script. Çocuk "Body": Wall layer, katı collider.
/// </summary>
public class HidingSpot : MonoBehaviour
{
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] Color occupiedTint = new Color(0.7f, 1f, 0.8f);
    [SerializeField] AudioClip doorSfx;

    /// <summary>Oyuncunun şu an saklandığı dolap (yoksa null).</summary>
    public static HidingSpot Current { get; private set; }

    InputAction interactAction;
    PlayerMovement nearby;
    PlayerMovement occupant;
    Vector2 entryPosition;
    Behaviour[] pausedBehaviours;
    Renderer[] hiddenRenderers;

    void Awake()
    {
        interactAction = new InputAction("Hide", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonSouth");
    }

    void OnEnable() => interactAction.Enable();
    void OnDisable() => interactAction.Disable();

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player == null || occupant != null) return;
        nearby = player;
        GameEvents.RaiseMessage("Press E to hide");
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (occupant == null && other.GetComponentInParent<PlayerMovement>() != null) nearby = null;
    }

    void Update()
    {
        if (!GameStateManager.IsPlaying || !interactAction.WasPressedThisFrame()) return;

        if (occupant != null) Leave();
        else if (nearby != null && Current == null) TryEnter();
    }

    void TryEnter()
    {
        foreach (GuardVision v in FindObjectsByType<GuardVision>())
        {
            if (!v.enabled || !v.CanSeePlayer) continue;
            GameEvents.RaiseMessage("You can't hide while you are being watched!");
            return;
        }

        occupant = nearby;
        Current = this;
        entryPosition = occupant.transform.position;

        // Oyuncunun kontrolünü ve fiziğini durdur (sadece şu an açık olanları, çıkınca aynılarını aç)
        pausedBehaviours = new Behaviour[]
        {
            occupant,
            occupant.GetComponent<PlayerWeapons>(),
            occupant.GetComponent<CoinThrower>(),
            occupant.GetComponent<PlayerGadgets>()
        };
        for (int i = 0; i < pausedBehaviours.Length; i++)
        {
            if (pausedBehaviours[i] != null && pausedBehaviours[i].enabled) pausedBehaviours[i].enabled = false;
            else pausedBehaviours[i] = null;
        }

        Rigidbody2D rb = occupant.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        occupant.transform.position = transform.position;

        hiddenRenderers = occupant.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in hiddenRenderers) r.enabled = false;

        if (sprite != null) sprite.color = occupiedTint;
        PlayDoor();
        GameEvents.RaiseMessage("Hidden. Press E to get out.");
    }

    void Leave()
    {
        PlayerMovement player = occupant;
        occupant = null;
        Current = null;

        player.transform.position = entryPosition;
        player.GetComponent<Rigidbody2D>().simulated = true;
        foreach (Behaviour b in pausedBehaviours) if (b != null) b.enabled = true;
        foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;

        nearby = player;
        if (sprite != null) sprite.color = Color.white;
        PlayDoor();
    }

    /// <summary>Köpek dolabı bulunca çağrılır: oyuncu dışarı çıkmak zorunda kalır.</summary>
    public void Expel(string message)
    {
        if (occupant == null) return;
        Leave();
        GameEvents.RaiseMessage(message);
        GameEvents.RaiseShake(0.2f);
    }

    void PlayDoor()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(doorSfx);
    }
}
