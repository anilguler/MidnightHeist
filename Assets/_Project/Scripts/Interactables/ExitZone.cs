using UnityEngine;

/// <summary>
/// Çıkış bölgesi (Collider2D, Is Trigger). Oyuncu anahtar kartıyla girerse level biter.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ExitZone : MonoBehaviour
{
    [SerializeField] bool requiresKeycard = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        var inventory = other.GetComponentInParent<PlayerInventory>();
        if (inventory == null) return;

        if (requiresKeycard && !inventory.HasKeycard)
        {
            GameEvents.RaiseMessage("You need the keycard to leave!");
            return;
        }

        GameEvents.RaiseLevelCompleted();
    }
}
