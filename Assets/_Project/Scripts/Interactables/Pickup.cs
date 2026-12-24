using UnityEngine;

public enum PickupType
{
    Keycard,
    Loot,
    Coin,
    Pistol,
    Silencer,
    Smoke,
    Meat
}

/// <summary>
/// Toplanabilir nesne. Collider2D (Is Trigger işaretli) gerekir.
/// Type'a göre anahtar kartı verir, skor ekler ya da para ekler.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Pickup : MonoBehaviour
{
    [SerializeField] PickupType type = PickupType.Loot;
    [Tooltip("Loot için skor, Coin için eklenecek adet, Pistol için mermi sayısı.")]
    [SerializeField] int value = 100;
    [SerializeField] AudioClip pickupSfx;
    [SerializeField] GameObject pickupEffectPrefab;

    void OnTriggerEnter2D(Collider2D other)
    {
        var inventory = other.GetComponentInParent<PlayerInventory>();
        if (inventory == null) return;

        switch (type)
        {
            case PickupType.Keycard:
                inventory.GiveKeycard();
                break;
            case PickupType.Loot:
                inventory.AddScore(value);
                break;
            case PickupType.Coin:
                inventory.AddCoins(value);
                break;
            case PickupType.Pistol:      // value = mermi sayısı
                var pistolOwner = other.GetComponentInParent<PlayerWeapons>();
                if (pistolOwner == null) return;
                pistolOwner.GivePistol(value);
                break;
            case PickupType.Silencer:
                var silencerOwner = other.GetComponentInParent<PlayerWeapons>();
                if (silencerOwner == null) return;
                silencerOwner.GiveSilencer();
                break;
            case PickupType.Smoke:       // value = adet
            case PickupType.Meat:
                var gadgetOwner = other.GetComponentInParent<PlayerGadgets>();
                if (gadgetOwner == null) return;
                if (type == PickupType.Smoke) gadgetOwner.GiveSmoke(value);
                else gadgetOwner.GiveMeat(value);
                break;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(pickupSfx);
        if (pickupEffectPrefab != null) Instantiate(pickupEffectPrefab, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }
}
