using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Duvara monteli güvenlik kamerası. Kafası iki uç arasında döner (tarama), uçlarda kısa bekler.
/// Görme testi muhafızlarla aynı: menzil → açı → Raycast2D (duvarlar görüşü keser).
/// Oyuncuyu detectTime boyunca görürse alarm verir (GameEvents.RaiseAlarm): AlarmSystem siren çalar
/// ve oyuncunun yerinde büyük bir ses yayınlar, muhafızlar oraya koşar.
/// Görürken tarama durur ve oyuncuyu izler; ışık sarıdan kırmızıya döner.
/// Tabancayla vurulabilir (IDamageable) ve sigorta kutusuyla kapatılabilir (IPowered).
/// </summary>
public class SecurityCamera : MonoBehaviour, IDamageable, IPowered
{
    [SerializeField] Transform head;
    [SerializeField] Light2D coneLight;
    [SerializeField] SpriteRenderer body;
    [SerializeField] Transform player;
    [SerializeField] LayerMask obstacleMask;

    [Header("Görme")]
    [SerializeField] float viewDistance = 7f;
    [SerializeField] float viewAngle = 50f;
    [SerializeField] float detectTime = 0.6f;

    [Header("Tarama")]
    [SerializeField] float sweepAngle = 100f;
    [SerializeField] float sweepSpeed = 35f;
    [SerializeField] float pauseTime = 1f;
    [SerializeField] float trackSpeed = 90f;

    [Header("Alarm")]
    [SerializeField] float alarmCooldown = 6f;
    [SerializeField] AudioClip spottedSfx;
    [SerializeField] AudioClip breakSfx;

    [Header("Renkler")]
    [SerializeField] Color idleColor = new Color(0.55f, 0.85f, 1f);
    [SerializeField] Color alarmColor = new Color(1f, 0.2f, 0.15f);

    float baseAngle;
    float offset;
    int sweepDir = 1;
    float pauseTimer;
    float detect;
    float nextAlarmTime;
    bool powered = true;
    bool broken;

    void Start()
    {
        baseAngle = head.eulerAngles.z;
        offset = 0f;
    }

    void Update()
    {
        bool working = powered && !broken;
        if (coneLight != null) coneLight.enabled = working;
        if (!working || !GameStateManager.IsPlaying) return;

        bool sees = CanSee(player.position);

        if (sees) Track();
        else Sweep();

        // Fark etme çubuğu: görürken dolar, görmezken boşalır
        detect = Mathf.MoveTowards(detect, sees ? detectTime : 0f, Time.deltaTime);

        if (sees && detect >= detectTime && Time.time >= nextAlarmTime)
        {
            nextAlarmTime = Time.time + alarmCooldown;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(spottedSfx);
            GameEvents.RaiseAlarm(player.position, "CAMERA spotted you! Guards are coming.");
        }

        if (coneLight != null)
        {
            coneLight.pointLightOuterRadius = viewDistance;
            coneLight.pointLightInnerRadius = viewDistance * 0.2f;
            coneLight.pointLightOuterAngle = viewAngle;
            coneLight.pointLightInnerAngle = viewAngle * 0.8f;
            coneLight.color = Color.Lerp(idleColor, alarmColor, detect / detectTime);
        }
    }

    void Sweep()
    {
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            return;
        }

        offset += sweepDir * sweepSpeed * Time.deltaTime;
        float half = sweepAngle / 2f;
        if (Mathf.Abs(offset) >= half)
        {
            offset = Mathf.Clamp(offset, -half, half);
            sweepDir = -sweepDir;
            pauseTimer = pauseTime;
        }
        head.rotation = Quaternion.Euler(0f, 0f, baseAngle + offset);
    }

    void Track()
    {
        Vector2 to = (Vector2)player.position - (Vector2)head.position;
        float target = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
        float half = sweepAngle / 2f;
        float wanted = Mathf.Clamp(Mathf.DeltaAngle(baseAngle, target), -half, half);
        offset = Mathf.MoveTowards(offset, wanted, trackSpeed * Time.deltaTime);
        head.rotation = Quaternion.Euler(0f, 0f, baseAngle + offset);
    }

    bool CanSee(Vector2 target)
    {
        Vector2 to = target - (Vector2)head.position;
        float distance = to.magnitude;
        if (distance > viewDistance) return false;
        if (Vector2.Angle(head.right, to) > viewAngle / 2f) return false;
        return Physics2D.Raycast(head.position, to.normalized, distance, obstacleMask).collider == null;
    }

    public void TakeDamage(int amount)
    {
        if (broken) return;
        broken = true;
        if (body != null) body.color = new Color(0.35f, 0.35f, 0.35f);
        head.Rotate(0f, 0f, -25f);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(breakSfx);
        GameEvents.RaiseMessage("Camera destroyed.");
    }

    public void SetPowered(bool on)
    {
        powered = on;
        detect = 0f;
    }

    void OnDrawGizmosSelected()
    {
        if (head == null) return;
        Gizmos.color = Color.cyan;
        float half = viewAngle / 2f;
        Vector3 o = head.position;
        Gizmos.DrawLine(o, o + Quaternion.Euler(0, 0, half) * head.right * viewDistance);
        Gizmos.DrawLine(o, o + Quaternion.Euler(0, 0, -half) * head.right * viewDistance);
    }
}
