using UnityEngine;

/// <summary>
/// Oyuncunun taşıdıkları: anahtar kartı, para (fırlatmak için) ve skor.
/// Değişince event yayınlar, HUD bunu dinler.
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    [SerializeField] PlayerStats stats;

    public bool HasKeycard { get; private set; }
    public int Coins { get; private set; }
    public int Score { get; private set; }

    void Start()
    {
        Coins = stats.startCoins;
        GameEvents.RaiseCoinsChanged(Coins);
        GameEvents.RaiseScoreChanged(Score);
        GameEvents.RaiseKeycardChanged(HasKeycard);
    }

    public void GiveKeycard()
    {
        HasKeycard = true;
        GameEvents.RaiseKeycardChanged(true);
        GameEvents.RaiseMessage("Keycard acquired! Find the exit.");
    }

    public void AddCoins(int amount)
    {
        Coins += amount;
        GameEvents.RaiseCoinsChanged(Coins);
    }

    public void AddScore(int amount)
    {
        Score += amount;
        GameEvents.RaiseScoreChanged(Score);
    }

    /// <summary>Para varsa bir tane harcar ve true döner.</summary>
    public bool TryUseCoin()
    {
        if (Coins <= 0) return false;
        Coins--;
        GameEvents.RaiseCoinsChanged(Coins);
        return true;
    }
}
