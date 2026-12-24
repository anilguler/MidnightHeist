using System;
using UnityEngine;

/// <summary>
/// Merkezi event merkezi. Sistemler birbirini Find ile aramaz, buradan haberleşir.
/// Yayınlayan Raise... metodunu çağırır, dinleyen += ile abone olur (OnEnable)
/// ve -= ile abonelikten çıkar (OnDisable).
/// </summary>
public static class GameEvents
{
    // --- Ses / algı ---
    /// <summary>Bir gürültü oldu: konum, yarıçap, kaynak nesne. Muhafızlar bunu dinler.</summary>
    public static event Action<Vector2, float, GameObject> Noise;

    // --- HUD verileri ---
    public static event Action<int, int> HealthChanged;      // mevcut, maksimum
    public static event Action<int> CoinsChanged;
    public static event Action<int> ScoreChanged;
    public static event Action<bool> KeycardChanged;
    /// <summary>0..1 arası alarm seviyesi. Muhafız AI'ı en yüksek değeri yayınlar.</summary>
    public static event Action<float> AlertChanged;
    public static event Action<string> MessageShown;

    // --- Oyun akışı ---
    public static event Action<GameState> GameStateChanged;
    public static event Action PlayerCaught;
    public static event Action LevelCompleted;

    // --- Geri bildirim ---
    public static event Action<float> ShakeRequested;        // şiddet
    public static event Action<MoveMode> Footstep;

    // --- Silahlar ---
    /// <summary>Elindeki silah, mermi, tabancası var mı, susturucusu var mı. HUD dinler.</summary>
    public static event Action<WeaponType, int, bool, bool> WeaponChanged;

    // --- Sahra malzemeleri ---
    /// <summary>Duman bombası ve et sayısı. HUD dinler.</summary>
    public static event Action<int, int> GadgetsChanged;

    // --- Alarm ---
    /// <summary>Bir muhafız ceset buldu (konum). AlarmSystem bunu binaya duyurur.</summary>
    public static event Action<Vector2> BodyFound;
    /// <summary>Genel alarm (konum, mesaj): ör. güvenlik kamerası oyuncuyu gördü.</summary>
    public static event Action<Vector2, string> Alarm;

    /// <summary>
    /// Domain reload kapalıyken static event'ler önceki oyundan kalabilir. Her oyun başında temizle.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAll()
    {
        Noise = null;
        HealthChanged = null;
        CoinsChanged = null;
        ScoreChanged = null;
        KeycardChanged = null;
        AlertChanged = null;
        MessageShown = null;
        GameStateChanged = null;
        PlayerCaught = null;
        LevelCompleted = null;
        ShakeRequested = null;
        Footstep = null;
        WeaponChanged = null;
        BodyFound = null;
        Alarm = null;
        GadgetsChanged = null;
    }

    public static void RaiseNoise(Vector2 position, float radius, GameObject source) => Noise?.Invoke(position, radius, source);
    public static void RaiseHealthChanged(int current, int max) => HealthChanged?.Invoke(current, max);
    public static void RaiseCoinsChanged(int coins) => CoinsChanged?.Invoke(coins);
    public static void RaiseScoreChanged(int score) => ScoreChanged?.Invoke(score);
    public static void RaiseKeycardChanged(bool hasKeycard) => KeycardChanged?.Invoke(hasKeycard);
    public static void RaiseAlertChanged(float alert01) => AlertChanged?.Invoke(Mathf.Clamp01(alert01));
    public static void RaiseMessage(string message) => MessageShown?.Invoke(message);
    public static void RaiseGameStateChanged(GameState state) => GameStateChanged?.Invoke(state);
    public static void RaisePlayerCaught() => PlayerCaught?.Invoke();
    public static void RaiseLevelCompleted() => LevelCompleted?.Invoke();
    public static void RaiseShake(float magnitude) => ShakeRequested?.Invoke(magnitude);
    public static void RaiseFootstep(MoveMode mode) => Footstep?.Invoke(mode);
    public static void RaiseWeaponChanged(WeaponType current, int ammo, bool hasPistol, bool hasSilencer) =>
        WeaponChanged?.Invoke(current, ammo, hasPistol, hasSilencer);
    public static void RaiseGadgetsChanged(int smoke, int meat) => GadgetsChanged?.Invoke(smoke, meat);
    public static void RaiseBodyFound(Vector2 position) => BodyFound?.Invoke(position);
    public static void RaiseAlarm(Vector2 position, string message) => Alarm?.Invoke(position, message);
}
