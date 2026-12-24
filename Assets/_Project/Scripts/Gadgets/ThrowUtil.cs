using UnityEngine;

/// <summary>Fırlatılan nesneler (para, duman, et) için ortak hesap: duvarın arkasına düşmesinler.</summary>
public static class ThrowUtil
{
    static readonly RaycastHit2D[] hits = new RaycastHit2D[1];

    /// <summary>Yolda katı bir duvar varsa mesafeyi duvarın hemen önüne kadar kısaltır.</summary>
    public static float ClampToWall(Vector2 origin, Vector2 direction, float distance, LayerMask wallMask)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(wallMask);
        int count = Physics2D.Raycast(origin, direction, filter, hits, distance);
        return count > 0 ? Mathf.Max(0.1f, hits[0].distance - 0.25f) : distance;
    }
}
