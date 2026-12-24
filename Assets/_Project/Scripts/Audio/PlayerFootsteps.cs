using UnityEngine;

/// <summary>
/// Oyuncunun adım seslerini çalar. PlayerMovement'ın yayınladığı Footstep event'ini dinler.
/// Moda göre ses seviyesi değişir: Sneak sessiz, Run yüksek.
/// </summary>
public class PlayerFootsteps : MonoBehaviour
{
    [SerializeField] AudioClip[] stepClips;
    [SerializeField, Range(0f, 1f)] float sneakVolume = 0.15f;
    [SerializeField, Range(0f, 1f)] float walkVolume = 0.4f;
    [SerializeField, Range(0f, 1f)] float runVolume = 0.8f;

    void OnEnable() => GameEvents.Footstep += OnFootstep;
    void OnDisable() => GameEvents.Footstep -= OnFootstep;

    void OnFootstep(MoveMode mode)
    {
        if (AudioManager.Instance == null || stepClips == null || stepClips.Length == 0) return;

        float volume = mode == MoveMode.Sneak ? sneakVolume : mode == MoveMode.Run ? runVolume : walkVolume;
        AudioManager.Instance.PlaySfx(stepClips[Random.Range(0, stepClips.Length)], volume);
    }
}
