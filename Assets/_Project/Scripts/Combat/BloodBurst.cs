using System.Collections;
using UnityEngine;

/// <summary>
/// Ölüm anındaki kan efekti: birkaç damla etrafa fışkırır, yavaşlayıp yere düşer,
/// altta bir kan gölü yavaşça büyür. Parçacık sistemi yerine basit sprite'lar kullanır
/// (2D ışıklandırmayla uyumlu, ek materyal gerekmez).
/// Kullanım: BloodBurst.Spawn(konum, damla sprite'ı, göl sprite'ı)
/// </summary>
public class BloodBurst : MonoBehaviour
{
    const int DropCount = 14;
    const float DropSpeedMin = 2f, DropSpeedMax = 5f, DropDrag = 7f;
    const float PoolGrowTime = 1.4f, PoolSize = 1.5f;

    public static void Spawn(Vector2 position, Sprite drop, Sprite pool)
    {
        GameObject go = new GameObject("BloodBurst");
        go.transform.position = position;
        go.AddComponent<BloodBurst>().StartCoroutine(Run(go.transform, drop, pool));
    }

    static IEnumerator Run(Transform root, Sprite dropSprite, Sprite poolSprite)
    {
        // Kan gölü (en altta, yavaşça büyür)
        Transform pool = null;
        if (poolSprite != null)
        {
            GameObject p = new GameObject("Pool");
            p.transform.SetParent(root, false);
            p.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = poolSprite;
            sr.sortingOrder = 2;
            pool = p.transform;
            pool.localScale = Vector3.zero;
        }

        // Fışkıran damlalar
        Transform[] drops = new Transform[dropSprite != null ? DropCount : 0];
        Vector2[] velocity = new Vector2[drops.Length];
        for (int i = 0; i < drops.Length; i++)
        {
            GameObject d = new GameObject("Drop");
            d.transform.SetParent(root, false);
            SpriteRenderer sr = d.AddComponent<SpriteRenderer>();
            sr.sprite = dropSprite;
            sr.sortingOrder = 4;
            float scale = Random.Range(0.6f, 1.4f);
            d.transform.localScale = new Vector3(scale, scale, 1f);
            drops[i] = d.transform;
            velocity[i] = Random.insideUnitCircle.normalized * Random.Range(DropSpeedMin, DropSpeedMax);
        }

        float t = 0f;
        while (t < PoolGrowTime)
        {
            t += Time.deltaTime;
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i].position += (Vector3)(velocity[i] * Time.deltaTime);
                velocity[i] = Vector2.MoveTowards(velocity[i], Vector2.zero, DropDrag * Time.deltaTime);
            }
            if (pool != null)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / PoolGrowTime) * PoolSize;
                pool.localScale = new Vector3(k, k, 1f);
            }
            yield return null;
        }

        // Damlalar yere düştü: zemin seviyesine indir
        foreach (Transform d in drops)
            d.GetComponent<SpriteRenderer>().sortingOrder = 2;
    }
}
