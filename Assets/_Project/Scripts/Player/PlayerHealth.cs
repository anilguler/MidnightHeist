using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Oyuncunun canı. Mermi ve lazer IDamageable üzerinden TakeDamage çağırır.
/// Muhafız yakalayınca Caught() çağırılır (direkt game over).
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] PlayerStats stats;
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] Color hitColor = Color.red;
    [SerializeField] float shakeOnHit = 0.2f;
    [SerializeField] AudioClip hitSfx;

    int current;
    float invulnerableUntil;
    bool dead;
    Color baseColor = Color.white;

    /// <summary>Hasar alınca tetiklenir (animasyon sürücüsü dinler).</summary>
    public event Action Damaged;

    public int Current => current;
    public bool IsDead => dead;

    void Start()
    {
        current = stats.maxHealth;
        if (sprite != null) baseColor = sprite.color;
        GameEvents.RaiseHealthChanged(current, stats.maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (dead || Time.time < invulnerableUntil) return;

        current = Mathf.Max(0, current - amount);
        invulnerableUntil = Time.time + stats.invulnerableTime;

        GameEvents.RaiseHealthChanged(current, stats.maxHealth);
        GameEvents.RaiseShake(shakeOnHit);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(hitSfx);
        Damaged?.Invoke();

        if (sprite != null) StartCoroutine(Flash());

        if (current <= 0) Die();
    }

    /// <summary>Muhafız yakaladı: can kaç olursa olsun oyun biter.</summary>
    public void Caught()
    {
        if (dead) return;
        current = 0;
        GameEvents.RaiseHealthChanged(current, stats.maxHealth);
        Die();
    }

    void Die()
    {
        dead = true;
        GameEvents.RaiseShake(0.4f);
        GameEvents.RaisePlayerCaught();
    }

    IEnumerator Flash()
    {
        sprite.color = hitColor;
        yield return new WaitForSeconds(0.1f);
        sprite.color = baseColor;
    }
}
