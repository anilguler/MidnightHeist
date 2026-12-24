using UnityEngine;

/// <summary>
/// Bina alarmı. Bir muhafız ceset bulunca (BodyFound) ya da bir kamera oyuncuyu görünce (Alarm) çalar:
/// siren sesi, ekran mesajı ve sarsıntı; ayrıca cesedin yerinde çok büyük yarıçaplı bir Noise
/// yayınlar. Böylece bütün muhafızlar (uyuyan bekçi dahil) kendi duyma sistemleriyle
/// alarmı "duyar" ve cesedin olduğu yere koşar. Yapay zekâya yeni kod gerekmez:
/// alarm, mevcut işitme algısının üzerine kurulu.
/// GameManager nesnesine eklenir.
/// </summary>
public class AlarmSystem : MonoBehaviour
{
    [SerializeField] float alarmRadius = 100f;
    [SerializeField] float cooldown = 3f;
    [SerializeField] AudioClip sirenSfx;
    [SerializeField] string message = "ALARM! A body was found!";

    float lastAlarmTime = -100f;

    void OnEnable()
    {
        GameEvents.BodyFound += OnBodyFound;
        GameEvents.Alarm += OnAlarm;
    }

    void OnDisable()
    {
        GameEvents.BodyFound -= OnBodyFound;
        GameEvents.Alarm -= OnAlarm;
    }

    void OnBodyFound(Vector2 position) => Trigger(position, message);

    void OnAlarm(Vector2 position, string text) => Trigger(position, text);

    void Trigger(Vector2 position, string text)
    {
        GameEvents.RaiseNoise(position, alarmRadius, gameObject);

        if (Time.time - lastAlarmTime < cooldown) return;   // aynı anda iki ceset: tek siren
        lastAlarmTime = Time.time;

        GameEvents.RaiseMessage(text);
        GameEvents.RaiseShake(0.2f);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(sirenSfx, 0.8f);
    }
}
