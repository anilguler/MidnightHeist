using UnityEngine;

/// <summary>
/// Oyuncunun tüm ayarlanabilir değerleri. Project penceresinde sağ tık:
/// Create > Heist > Player Stats. Değerleri kod değiştirmeden Inspector'dan ayarla.
/// </summary>
[CreateAssetMenu(menuName = "Heist/Player Stats", fileName = "PlayerStats")]
public class PlayerStats : ScriptableObject
{
    [Header("Hız (birim/saniye)")]
    public float sneakSpeed = 1.5f;
    public float walkSpeed = 3.5f;
    public float runSpeed = 6f;

    [Header("Game feel: ivmelenme")]
    [Tooltip("Hedef hıza ulaşma ivmesi. Yüksek = keskin, düşük = kaygan.")]
    public float acceleration = 25f;
    [Tooltip("Tuşu bırakınca durma ivmesi.")]
    public float deceleration = 35f;

    [Header("Gürültü yarıçapı (muhafızlar bunu duyar)")]
    public float sneakNoise = 1f;
    public float walkNoise = 3f;
    public float runNoise = 6f;

    [Header("Adım aralığı (saniye)")]
    public float sneakStepInterval = 0.7f;
    public float walkStepInterval = 0.45f;
    public float runStepInterval = 0.3f;

    [Header("Can")]
    public int maxHealth = 3;
    public float invulnerableTime = 1f;

    [Header("Para fırlatma")]
    public int startCoins = 3;
    public float throwRange = 7f;
    public float coinSpeed = 12f;
    public float coinNoiseRadius = 7f;

    public float GetSpeed(MoveMode mode)
    {
        switch (mode)
        {
            case MoveMode.Sneak: return sneakSpeed;
            case MoveMode.Run: return runSpeed;
            default: return walkSpeed;
        }
    }

    public float GetNoise(MoveMode mode)
    {
        switch (mode)
        {
            case MoveMode.Sneak: return sneakNoise;
            case MoveMode.Run: return runNoise;
            default: return walkNoise;
        }
    }

    public float GetStepInterval(MoveMode mode)
    {
        switch (mode)
        {
            case MoveMode.Sneak: return sneakStepInterval;
            case MoveMode.Run: return runStepInterval;
            default: return walkStepInterval;
        }
    }
}
