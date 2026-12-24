using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Gürültülü zemin (cam kırıkları). Bu tilemap'te karo olan hücrede yürüyen ya da koşan oyuncunun
/// adım sesi yarıçapı multiplier ile çarpılır ve çıtırtı sesi çalar. Sneak ile sessiz geçilir.
/// "NoisyFloor" tilemap nesnesine eklenir (collider yok, sadece görsel + bu kontrol).
/// </summary>
[RequireComponent(typeof(Tilemap))]
public class NoisyFloor : MonoBehaviour
{
    [SerializeField] float multiplier = 3f;
    [SerializeField] AudioClip crunchSfx;

    static NoisyFloor instance;
    Tilemap tilemap;

    void Awake()
    {
        instance = this;
        tilemap = GetComponent<Tilemap>();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>Bu konumda bu modla atılan adımın ses çarpanı (gürültülü zemin yoksa 1).</summary>
    public static float Multiplier(Vector2 position, MoveMode mode)
    {
        if (instance == null || mode == MoveMode.Sneak) return 1f;
        if (!instance.tilemap.HasTile(instance.tilemap.WorldToCell(position))) return 1f;

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(instance.crunchSfx, mode == MoveMode.Run ? 0.9f : 0.6f);
        return instance.multiplier;
    }
}
