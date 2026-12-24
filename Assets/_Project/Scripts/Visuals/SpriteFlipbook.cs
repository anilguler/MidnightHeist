using UnityEngine;

/// <summary>Hıza bağlı kare animasyonu: nesne hızlandıkça kareler hızlanır, durunca ilk karede bekler.</summary>
public class SpriteFlipbook : MonoBehaviour
{
    [SerializeField] Rigidbody2D body;
    [SerializeField] SpriteRenderer target;
    [SerializeField] Sprite[] frames;
    [SerializeField] float framesPerUnit = 4f;
    [SerializeField] int idleFrame = 1;

    float progress;

    void Update()
    {
        if (frames == null || frames.Length == 0) return;

        float speed = body.linearVelocity.magnitude;
        if (speed < 0.1f)
        {
            target.sprite = frames[Mathf.Clamp(idleFrame, 0, frames.Length - 1)];
            return;
        }
        progress += speed * framesPerUnit * Time.deltaTime;
        target.sprite = frames[(int)progress % frames.Length];
    }
}
