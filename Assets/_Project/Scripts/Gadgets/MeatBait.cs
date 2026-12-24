using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Yere atılmış et. Köpek kokusunu alırsa gelip yer ve o sırada oyuncuyla ilgilenmez.
/// Sahnedeki etler statik listede durur; köpeğin burnu TryGetNearest ile en yakını sorar.
/// </summary>
public class MeatBait : MonoBehaviour
{
    const float EatTime = 6f;
    const float SpoilTime = 30f;   // köpek ulaşamazsa sonsuza kadar beklemesin

    static readonly List<MeatBait> all = new List<MeatBait>();

    float eaten;

    public Vector2 Position => transform.position;

    void Start() => Destroy(gameObject, SpoilTime);

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    /// <summary>Yarıçap içindeki en yakın eti bulur. Yoksa false döner.</summary>
    public static bool TryGetNearest(Vector2 position, float radius, out MeatBait nearest)
    {
        nearest = null;
        float best = radius;
        foreach (MeatBait m in all)
        {
            float d = Vector2.Distance(position, m.Position);
            if (d > best) continue;
            best = d;
            nearest = m;
        }
        return nearest != null;
    }

    /// <summary>Köpek yerken her adımda çağrılır. Et küçülür, bitince yok olur.</summary>
    public void Eat(float seconds)
    {
        eaten += seconds;
        float left = Mathf.Clamp01(1f - eaten / EatTime);
        transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, left);
        if (eaten >= EatTime) Destroy(gameObject);
    }
}
