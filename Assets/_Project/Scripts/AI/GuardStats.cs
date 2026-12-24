using UnityEngine;

/// <summary>
/// Muhafızın ayarlanabilir değerleri. Create > Heist > Guard Stats ile asset oluşturulur.
/// Oyun çalışırken Inspector'dan değiştirilebilir.
/// </summary>
[CreateAssetMenu(fileName = "GuardStats", menuName = "Heist/Guard Stats")]
public class GuardStats : ScriptableObject
{
    [Header("Devriye")]
    public float patrolSpeed = 2f;
    public float waypointWaitTime = 1f;
    public float arriveDistance = 0.1f;

    [Header("Görme")]
    public float viewDistance = 6f;
    public float viewAngle = 90f;

    [Header("Kovalama ve arama")]
    public float alertChangeSpeed = 1.5f;
    public float chaseSpeed = 4.5f;
    public float investigateSpeed = 3f;
    public float searchTime = 4f;
    public float catchDistance = 0.6f;
    public float shootRange = 5f;
    
    [Header("Uyuma")]
    public float wakeTime = 2f;

    
}


