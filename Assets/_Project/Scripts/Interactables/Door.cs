using UnityEngine;

/// <summary>
/// Anahtar kartı gerektiren kapı.
/// Kurulum: kapı nesnesine iki Collider2D ekle:
///   1) normal (katı) collider  -> "Solid Collider" alanına ata
///   2) daha büyük, Is Trigger işaretli collider (kapıya yaklaşınca algılar)
/// Oyuncu kartla yaklaşırsa kapı açılır: katı collider kapanır, sprite değişir.
/// AI için: kapının açık olup olmadığı IsOpen ile okunabilir.
/// </summary>
public class Door : MonoBehaviour
{
    [SerializeField] bool requiresKeycard = true;
    [SerializeField] Collider2D solidCollider;
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] Sprite openSprite;
    [SerializeField] AudioClip openSfx;
    [SerializeField] AudioClip lockedSfx;
    [SerializeField] float lockedMessageCooldown = 1.5f;

    float nextLockedMessage;

    public bool IsOpen { get; private set; }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (IsOpen) return;

        var inventory = other.GetComponentInParent<PlayerInventory>();
        if (inventory == null) return;

        if (!requiresKeycard || inventory.HasKeycard)
        {
            Open();
        }
        else if (Time.time >= nextLockedMessage)
        {
            nextLockedMessage = Time.time + lockedMessageCooldown;
            GameEvents.RaiseMessage("Locked. You need the keycard.");
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(lockedSfx);
        }
    }

    public void Open()
    {
        IsOpen = true;
        if (solidCollider != null) solidCollider.enabled = false;

        if (sprite != null)
        {
            if (openSprite != null) sprite.sprite = openSprite;
            else sprite.enabled = false;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(openSfx);
    }
}
