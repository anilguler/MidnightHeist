using UnityEngine;

/// <summary>
/// Muhafızın / bekçinin canı. Tabanca mermisi TakeDamage ile, bıçak Kill ile öldürür.
/// Ölünce: tüm davranış bileşenlerini (beyin, devriye, görme, duyma, ses, silah) kapatır,
/// fiziği ve çarpışmayı kapatır, sprite'ı karartır, altına kan lekesi koyar ve
/// GuardBody ekler (diğer muhafızlar cesedi görebilsin diye).
/// Yapay zekâ kararı vermez; sadece ölüm durumunu uygular.
/// </summary>
public class GuardHealth : MonoBehaviour, IDamageable
{
    [SerializeField] int maxHealth = 2;
    [SerializeField] Transform visual;
    [SerializeField] GuardVision vision;
    [SerializeField] Sprite bloodSprite;      // kan gölü
    [SerializeField] Sprite bloodDropSprite;  // fışkıran damla
    [SerializeField] Color deadTint = new Color(0.85f, 0.8f, 0.8f);
    [SerializeField] Color hitColor = new Color(1f, 0.4f, 0.4f);
    [SerializeField] AudioClip hitSfx;

    int current;

    public bool IsDead { get; private set; }

    /// <summary>Bu muhafız şu an oyuncuyu görüyor mu? (Bıçak kuralı için.)</summary>
    public bool SeesPlayer => vision != null && vision.enabled && vision.CanSeePlayer;

    void Awake()
    {
        current = maxHealth;
        if (vision == null) vision = GetComponent<GuardVision>();
    }

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        current -= amount;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(hitSfx, 0.7f);

        if (current <= 0) Die();
        else StartCoroutine(Flash());
    }

    public void Kill()
    {
        if (!IsDead) Die();
    }

    void Die()
    {
        IsDead = true;

        // Davranışı durdur
        foreach (MonoBehaviour mb in GetComponents<MonoBehaviour>())
            if (mb != this) mb.enabled = false;
        foreach (AudioSource a in GetComponents<AudioSource>())
            a.Stop();

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }
        foreach (Collider2D c in GetComponents<Collider2D>())
            c.enabled = false;

        // "!" ve "Zzz" gibi ikonları gizle (Visual hariç tüm çocuklar)
        foreach (Transform child in transform)
            if (child != visual) child.gameObject.SetActive(false);

        // Ceset görünümü: karart, biraz döndür, karakterlerin altına al
        if (visual != null)
        {
            visual.Rotate(0f, 0f, 70f);
            foreach (SpriteRenderer sr in visual.GetComponentsInChildren<SpriteRenderer>())
            {
                sr.color = deadTint;
                sr.sortingOrder = 3;   // kan gölünün üstünde, yaşayanların altında
            }
        }

        // Kan fışkırması + büyüyen kan gölü
        BloodBurst.Spawn(transform.position, bloodDropSprite, bloodSprite);

        // Karanlıkta ceset seçilebilsin: hafif kırmızı ışık
        GameObject glow = new GameObject("CorpseGlow");
        glow.transform.SetParent(transform, false);
        var light = glow.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
        light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
        light.color = new Color(1f, 0.35f, 0.3f);
        light.intensity = 0.45f;
        light.pointLightOuterRadius = 1.3f;
        light.pointLightInnerRadius = 0.2f;

        gameObject.AddComponent<GuardBody>();
    }

    System.Collections.IEnumerator Flash()
    {
        if (visual == null) yield break;
        SpriteRenderer[] srs = visual.GetComponentsInChildren<SpriteRenderer>();
        foreach (SpriteRenderer sr in srs) sr.color = hitColor;
        yield return new WaitForSeconds(0.1f);
        foreach (SpriteRenderer sr in srs) if (!IsDead) sr.color = Color.white;
    }
}
