using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sağ alttaki silah göstergesi: elindeki silah, mermi sayısı, tabanca ve susturucu ikonları.
/// GameEvents.WeaponChanged ile güncellenir (Update yok).
/// </summary>
public class WeaponHud : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] Image knifeIcon;
    [SerializeField] Image pistolIcon;
    [SerializeField] Image silencerIcon;
    [SerializeField] Color activeColor = Color.white;
    [SerializeField] Color inactiveColor = new Color(1f, 1f, 1f, 0.35f);

    void OnEnable() => GameEvents.WeaponChanged += OnWeaponChanged;
    void OnDisable() => GameEvents.WeaponChanged -= OnWeaponChanged;

    void Start() => OnWeaponChanged(WeaponType.Knife, 0, false, false);

    void OnWeaponChanged(WeaponType current, int ammo, bool hasPistol, bool hasSilencer)
    {
        if (label != null)
        {
            label.text = current == WeaponType.Knife
                ? "KNIFE" + (hasPistol ? "   <size=70%>[2] pistol</size>" : "")
                : "PISTOL  " + ammo + (hasSilencer ? "  <size=70%>silenced</size>" : "  <size=70%>LOUD</size>");
        }

        if (knifeIcon != null)
            knifeIcon.color = current == WeaponType.Knife ? activeColor : inactiveColor;

        if (pistolIcon != null)
        {
            pistolIcon.gameObject.SetActive(hasPistol);
            pistolIcon.color = current == WeaponType.Pistol ? activeColor : inactiveColor;
        }

        if (silencerIcon != null)
            silencerIcon.gameObject.SetActive(hasSilencer);
    }
}
