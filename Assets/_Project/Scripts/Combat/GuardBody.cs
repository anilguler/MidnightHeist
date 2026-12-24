using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir muhafız cesedi. Ölen muhafıza GuardHealth tarafından eklenir.
/// Tüm cesetler statik All listesinde durur; görme kodu bu listeyi tarayıp ceset görebilir.
/// Bir ceset bir kez bulunduktan sonra Discovered olur, başka alarma sebep olmaz.
/// </summary>
public class GuardBody : MonoBehaviour
{
    public static readonly List<GuardBody> All = new List<GuardBody>();

    public bool Discovered { get; private set; }
    public Vector2 Position => transform.position;

    public void MarkDiscovered() => Discovered = true;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
}
