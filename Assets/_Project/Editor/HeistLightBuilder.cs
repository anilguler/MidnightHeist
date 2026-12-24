using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// Editör aracı: Level sahnesine gece aydınlatmasını kurar.
/// Global ışık (karanlık), duvar gölgeleri, muhafız fenerleri (görüş konisi), "!" ve "Zzz" ikonları,
/// oyuncu ışığı ve lazer/çıkış/kart/ganimet parıltıları. Tekrar çalıştırılabilir; var olanı günceller.
/// </summary>
public static class HeistLightBuilder
{
    [MenuItem("Heist/Setup Lights (open Level scene)")]
    internal static void Setup()
    {
        Undo.SetCurrentGroupName("Setup Lights");
        int group = Undo.GetCurrentGroup();

        // 1) Karanlık: global ışık
        Light2D global = null;
        foreach (Light2D l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            if (l.lightType == Light2D.LightType.Global) global = l;
        if (global == null)
        {
            GameObject go = new GameObject("Global Light 2D");
            Undo.RegisterCreatedObjectUndo(go, "Global Light");
            global = go.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
        }
        Undo.RecordObject(global, "Global Light");
        global.intensity = 0.3f;
        global.color = new Color(0.55f, 0.62f, 0.95f);

        // 2) Duvarlar gölge düşürsün (fener duvarın arkasını aydınlatmasın)
        foreach (Tilemap tm in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            if (tm.name != "Walls") continue;
            ShadowCaster2D sc = tm.GetComponent<ShadowCaster2D>();
            if (sc == null) sc = Undo.AddComponent<ShadowCaster2D>(tm.gameObject);
            sc.selfShadows = false;
        }

        // 3) Muhafız ve bekçi fenerleri + ikonlar
        int guards = 0;
        foreach (GuardVision vision in Object.FindObjectsByType<GuardVision>(FindObjectsSortMode.None))
        {
            if (vision.GetComponent<DogBark>() != null) continue;   // köpeğin feneri ve canı yok
            SerializedObject vso = new SerializedObject(vision);
            Transform visual = vso.FindProperty("visual").objectReferenceValue as Transform;
            Object stats = vso.FindProperty("stats").objectReferenceValue;
            if (visual == null) continue;

            Light2D flash = Child(visual, "Flashlight").gameObject.GetComponent<Light2D>();
            if (flash == null) flash = Undo.AddComponent<Light2D>(visual.Find("Flashlight").gameObject);
            flash.transform.localPosition = Vector3.zero;
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, -90f); // Light2D +Y'ye bakar, muhafız +X'e
            flash.lightType = Light2D.LightType.Point;
            flash.intensity = 1.2f;
            flash.falloffIntensity = 0.6f;
            flash.shadowsEnabled = true;
            flash.shadowIntensity = 0.9f;

            VisionLight vl = flash.GetComponent<VisionLight>();
            if (vl == null) vl = Undo.AddComponent<VisionLight>(flash.gameObject);
            SetRef(vl, "vision", vision);
            SetRef(vl, "stats", stats);

            // "!" ikonu (kökün çocuğu, dönmez)
            Transform alert = Child(vision.transform, "AlertIcon", true);
            MakeText(alert, "!", 8f, new Color(1f, 0.3f, 0.2f), new Vector3(0f, 0.85f, 0f));
            AlertIcon ai = vision.GetComponent<AlertIcon>();
            if (ai == null) ai = Undo.AddComponent<AlertIcon>(vision.gameObject);
            SetRef(ai, "vision", vision);
            SetRef(ai, "icon", alert.gameObject);

            // Uyuyan bekçiye "Zzz"
            SleeperBrain sleeper = vision.GetComponent<SleeperBrain>();
            if (sleeper != null)
            {
                Transform zzz = Child(vision.transform, "Zzz", true);
                MakeText(zzz, "Zzz", 4f, new Color(0.75f, 0.85f, 1f), new Vector3(0.45f, 0.65f, 0f));
                SetRef(sleeper, "sleepIcon", zzz.gameObject);
            }
            guards++;
        }

        // 4) Oyuncunun etrafında küçük ışık
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();
        if (player != null)
            Glow(player.transform, "PlayerLight", new Color(1f, 0.95f, 0.85f), 3f, 0.7f, true);

        // 5) Parıltılar
        foreach (LaserTrap laser in Object.FindObjectsByType<LaserTrap>(FindObjectsSortMode.None))
        {
            Light2D l = Glow(laser.transform, "LaserGlow", new Color(1f, 0.15f, 0.1f), 1.8f, 0.9f, false);
            LightFollowsRenderer f = l.GetComponent<LightFollowsRenderer>();
            if (f == null) f = Undo.AddComponent<LightFollowsRenderer>(l.gameObject);
            SetRef(f, "target", new SerializedObject(laser).FindProperty("beam").objectReferenceValue);
        }

        ExitZone exit = Object.FindFirstObjectByType<ExitZone>();
        if (exit != null) Glow(exit.transform, "ExitGlow", new Color(0.3f, 1f, 0.45f), 2.5f, 1f, false);

        foreach (Pickup p in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None))
        {
            int type = new SerializedObject(p).FindProperty("type").enumValueIndex;
            if (type == (int)PickupType.Keycard) Glow(p.transform, "Glow", new Color(0.3f, 0.75f, 1f), 1.5f, 1f, false);
            else if (type == (int)PickupType.Loot) Glow(p.transform, "Glow", new Color(1f, 0.8f, 0.3f), 1.2f, 0.7f, false);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(global.gameObject.scene);
        Debug.Log("Heist: Işıklar kuruldu (" + guards + " fener). Sahneyi kaydet (Cmd+S).");
    }

    // ---------------------------------------------------------------- yardımcılar

    static Transform Child(Transform parent, string name, bool rect = false)
    {
        Transform t = parent.Find(name);
        if (t != null) return t;
        GameObject go = rect ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Light2D Glow(Transform parent, string name, Color color, float radius, float intensity, bool shadows)
    {
        Transform t = Child(parent, name);
        Light2D l = t.GetComponent<Light2D>();
        if (l == null) l = Undo.AddComponent<Light2D>(t.gameObject);
        t.localPosition = Vector3.zero;
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightInnerRadius = radius * 0.2f;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerAngle = 360f;
        l.pointLightOuterAngle = 360f;
        l.falloffIntensity = 0.6f;
        l.shadowsEnabled = shadows;
        l.shadowIntensity = 0.8f;
        return l;
    }

    static void MakeText(Transform t, string text, float size, Color color, Vector3 localPos)
    {
        TextMeshPro tmp = t.GetComponent<TextMeshPro>();
        if (tmp == null) tmp = Undo.AddComponent<TextMeshPro>(t.gameObject);
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.sortingOrder = 50;
        tmp.rectTransform.sizeDelta = new Vector2(2f, 1f);
        t.localPosition = localPos;
        t.localRotation = Quaternion.identity;
    }

    static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) return;
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
