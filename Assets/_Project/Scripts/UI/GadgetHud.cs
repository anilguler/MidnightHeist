using TMPro;
using UnityEngine;

/// <summary>Sol üstte duman bombası ve et sayısı. GadgetsChanged event'iyle güncellenir.</summary>
public class GadgetHud : MonoBehaviour
{
    [SerializeField] TMP_Text label;

    void OnEnable() => GameEvents.GadgetsChanged += OnChanged;
    void OnDisable() => GameEvents.GadgetsChanged -= OnChanged;

    void OnChanged(int smoke, int meat)
    {
        if (label != null) label.text = $"[G] Smoke {smoke}   [R] Meat {meat}";
    }
}
