using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyuncunun koku izi. Yürüdükçe yere zaman damgalı koku noktaları bırakır; noktalar bir süre sonra silinir.
/// Köpek, burnunun yarıçapındaki EN TAZE noktayı sorar (TryGetFreshest): her varışta daha tazesi
/// menzile girdiği için iz, oyuncunun geçtiği yolu adım adım takip ettirir.
/// Sneak ile bırakılan iz daha çabuk uçar. İz, oyuncu görsün diye soluk yeşil noktalarla çizilir.
/// </summary>
public class ScentTrail : MonoBehaviour
{
    [SerializeField] PlayerMovement movement;
    [SerializeField] Sprite dotSprite;
    [SerializeField] float spacing = 0.6f;
    [SerializeField] float lifetime = 12f;
    [SerializeField] float sneakLifetime = 5f;
    [SerializeField] Color dotColor = new Color(0.55f, 1f, 0.45f, 0.35f);

    class Point
    {
        public Vector2 position;
        public float born;
        public float life;
        public SpriteRenderer dot;
        public bool Alive => Time.time - born < life;
    }

    static ScentTrail instance;
    readonly List<Point> points = new List<Point>();   // eskiden yeniye sıralı

    void Awake() => instance = this;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Update()
    {
        Vector2 here = transform.position;
        bool walking = movement.enabled && movement.IsMoving;

        if (walking && (points.Count == 0 || Vector2.Distance(points[points.Count - 1].position, here) >= spacing))
            Drop(here);

        for (int i = points.Count - 1; i >= 0; i--)
        {
            Point p = points[i];
            if (!p.Alive)
            {
                if (p.dot != null) Destroy(p.dot.gameObject);
                points.RemoveAt(i);
                continue;
            }
            Color c = dotColor;
            c.a *= 1f - (Time.time - p.born) / p.life;
            p.dot.color = c;
        }
    }

    void Drop(Vector2 position)
    {
        GameObject go = new GameObject("Scent");
        go.transform.position = position;
        SpriteRenderer dot = go.AddComponent<SpriteRenderer>();
        dot.sprite = dotSprite;
        dot.sortingOrder = 2;

        points.Add(new Point
        {
            position = position,
            born = Time.time,
            life = movement.Mode == MoveMode.Sneak ? sneakLifetime : lifetime,
            dot = dot
        });
    }

    /// <summary>Yarıçap içindeki en taze koku noktasını verir. Koku yoksa false döner.</summary>
    public static bool TryGetFreshest(Vector2 position, float radius, out Vector2 scent)
    {
        scent = position;
        if (instance == null) return false;

        for (int i = instance.points.Count - 1; i >= 0; i--)   // sondan başa: en tazesi önce
        {
            Point p = instance.points[i];
            if (!p.Alive || Vector2.Distance(position, p.position) > radius) continue;
            scent = p.position;
            return true;
        }
        return false;
    }
}
