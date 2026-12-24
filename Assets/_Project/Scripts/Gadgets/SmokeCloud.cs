using UnityEngine;

/// <summary>
/// Duman bulutu: görüşü keser. Püf noktası: bulutun collider'ı "Wall" layer'ında bir TRIGGER.
/// Muhafızların ve kameraların görme ışını (Raycast2D, Wall maskesi) buluta çarpınca durur, yani
/// görme koduna tek satır eklemeden duman onları kör eder. Trigger olduğu için herkes içinden geçebilir.
/// </summary>
public class SmokeCloud : MonoBehaviour
{
    const float Radius = 2.2f, GrowTime = 0.5f, LifeTime = 7f, FadeTime = 1.5f;
    const int PuffCount = 12;

    SpriteRenderer[] puffs;
    CircleCollider2D zone;
    float age;

    public static void Spawn(Vector2 position, Sprite puff)
    {
        GameObject go = new GameObject("SmokeCloud") { layer = LayerMask.NameToLayer("Wall") };
        go.transform.position = position;
        go.AddComponent<SmokeCloud>().Build(puff);
    }

    void Build(Sprite puff)
    {
        zone = gameObject.AddComponent<CircleCollider2D>();
        zone.isTrigger = true;
        zone.radius = 0.1f;

        puffs = new SpriteRenderer[PuffCount];
        for (int i = 0; i < PuffCount; i++)
        {
            GameObject p = new GameObject("Puff");
            p.transform.SetParent(transform, false);
            p.transform.localPosition = Random.insideUnitCircle * (Radius * 0.65f);
            puffs[i] = p.AddComponent<SpriteRenderer>();
            puffs[i].sprite = puff;
            puffs[i].sortingOrder = 20;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= LifeTime) { Destroy(gameObject); return; }

        float grow = Mathf.Clamp01(age / GrowTime);
        float fade = Mathf.Clamp01((LifeTime - age) / FadeTime);
        zone.radius = Mathf.Lerp(0.1f, Radius, grow);
        zone.enabled = fade > 0.5f;      // dağılırken artık görüşü kesmez

        for (int i = 0; i < puffs.Length; i++)
        {
            float size = Mathf.Lerp(0.5f, 2.6f + 0.2f * (i % 3), grow);
            puffs[i].transform.localScale = new Vector3(size, size, 1f);
            puffs[i].transform.Rotate(0f, 0f, (i % 2 == 0 ? 12f : -12f) * Time.deltaTime);
            puffs[i].color = new Color(0.78f, 0.82f, 0.88f, 0.55f * fade);
        }
    }
}
