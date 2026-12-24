
using UnityEngine;

public class DogNose : MonoBehaviour
{
    [SerializeField] float scentRadius = 3.5f;
    [SerializeField] float meatRadius = 7f;

    public bool SmellsPlayer { get; private set; }
    public Vector2 ScentPosition { get; private set; }
    public MeatBait Meat { get; private set; }

    void FixedUpdate()
    {
        SmellsPlayer = ScentTrail.TryGetFreshest(
            transform.position,
            scentRadius,
            out Vector2 scent
        );

        if (SmellsPlayer)
            ScentPosition = scent;

        MeatBait.TryGetNearest(
            transform.position,
            meatRadius,
            out MeatBait meat
        );

        Meat = meat;
    }
}
