using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Editör aracı: silah sistemini Level sahnesine kurar.
/// Oyuncuya PlayerWeapons (bıçak/tabanca), muhafızlara GuardHealth, depoya silah kutusu,
/// ofise susturucu, HUD'a silah göstergesi ve PlayerBullet prefab'ı. Tekrar çalıştırılabilir.
/// </summary>
public static class HeistWeaponBuilder
{
    const int OffsetX = -4, OffsetY = 4;   // HeistLevelBuilder ile aynı ızgara
    static Vector3Int Cell(Vector2Int p) => new Vector3Int(p.x + OffsetX, OffsetY - p.y, 0);
    static Vector3 World(Vector2Int p) => new Vector3(p.x + OffsetX + 0.5f, OffsetY - p.y + 0.5f, 0f);
    static Vector2Int GridOf(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x) - OffsetX, OffsetY - Mathf.FloorToInt(world.y));

    const string Sfx = "Assets/_Project/Audio/Sfx/";

    [MenuItem("Heist/Setup Weapons (open Level01)")]
    internal static void Setup()
    {
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();
        Canvas canvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).FirstOrDefault(c => c.GetComponent<HudController>() != null);
        Tilemap floor = FindTilemap("Floor"), walls = FindTilemap("Walls");
        if (player == null || canvas == null || floor == null || walls == null)
        {
            EditorUtility.DisplayDialog("Heist", "Player, HUD Canvas, Floor veya Walls bulunamadı. Level01'i aç.", "Tamam");
            return;
        }

        Undo.SetCurrentGroupName("Setup Weapons");
        int group = Undo.GetCurrentGroup();

        PrepareSprite("Assets/_Project/Art/PNG/weapon_gun.png", 32);
        PrepareSprite("Assets/_Project/Art/PNG/weapon_silencer.png", 32);
        PrepareSprite("Assets/_Project/Art/Generated/hitman1_knife.png", 64);
        PrepareSprite("Assets/_Project/Art/Generated/knife_icon.png", 32);
        PrepareSprite("Assets/_Project/Art/Generated/blood_pool.png", 64);
        PrepareSprite("Assets/_Project/Art/Generated/blood_drop.png", 64);
        Bullet playerBullet = EnsurePlayerBullet();
        int enemyLayer = LayerMask.NameToLayer("Enemy");

        // ---- 1) Oyuncu
        Transform visual = new SerializedObject(player).FindProperty("visual").objectReferenceValue as Transform;
        if (visual == null) visual = player.transform.Find("Visual");

        Transform muzzle = visual.Find("FirePoint");
        if (muzzle == null)
        {
            GameObject go = new GameObject("FirePoint");
            Undo.RegisterCreatedObjectUndo(go, "FirePoint");
            go.transform.SetParent(visual, false);
            muzzle = go.transform;
        }
        muzzle.localPosition = new Vector3(0.55f, -0.12f, 0f);

        PlayerWeapons weapons = player.GetComponent<PlayerWeapons>();
        if (weapons == null) weapons = Undo.AddComponent<PlayerWeapons>(player.gameObject);
        SerializedObject w = new SerializedObject(weapons);
        w.FindProperty("movement").objectReferenceValue = player;
        w.FindProperty("visual").objectReferenceValue = visual;
        w.FindProperty("firePoint").objectReferenceValue = muzzle;
        w.FindProperty("knifeSprite").objectReferenceValue = FirstSprite("Assets/_Project/Art/Generated/hitman1_knife.png");
        w.FindProperty("pistolSprite").objectReferenceValue = FirstSprite("Assets/_Project/Art/PNG/Hitman 1/hitman1_gun.png");
        w.FindProperty("silencedSprite").objectReferenceValue = FirstSprite("Assets/_Project/Art/PNG/Hitman 1/hitman1_silencer.png");
        w.FindProperty("enemyMask").intValue = 1 << enemyLayer;
        w.FindProperty("knifeSfx").objectReferenceValue = Clip("knife");
        w.FindProperty("bulletPrefab").objectReferenceValue = playerBullet;
        w.FindProperty("shotSfx").objectReferenceValue = Clip("gunshot");
        w.FindProperty("silencedShotSfx").objectReferenceValue = Clip("gunshot_silenced");
        w.FindProperty("emptySfx").objectReferenceValue = Clip("empty_click");
        w.FindProperty("pickupSfx").objectReferenceValue = Clip("weapon_pickup");
        w.ApplyModifiedPropertiesWithoutUndo();

        // ---- 2) Muhafızlar ve bekçi ölebilir
        Sprite blood = FirstSprite("Assets/_Project/Art/Generated/blood_pool.png");
        Sprite drop = FirstSprite("Assets/_Project/Art/Generated/blood_drop.png");
        int guards = 0;
        foreach (GuardVision vision in Object.FindObjectsByType<GuardVision>(FindObjectsSortMode.None))
        {
            if (vision.GetComponent<DogBark>() != null) continue;   // köpeğin feneri ve canı yok
            GuardHealth gh = vision.GetComponent<GuardHealth>();
            if (gh == null) gh = Undo.AddComponent<GuardHealth>(vision.gameObject);
            SerializedObject g = new SerializedObject(gh);
            g.FindProperty("visual").objectReferenceValue = new SerializedObject(vision).FindProperty("visual").objectReferenceValue;
            g.FindProperty("vision").objectReferenceValue = vision;
            g.FindProperty("bloodSprite").objectReferenceValue = blood;
            g.FindProperty("bloodDropSprite").objectReferenceValue = drop;
            g.FindProperty("deadTint").colorValue = new Color(0.85f, 0.8f, 0.8f);
            g.FindProperty("hitSfx").objectReferenceValue = Clip("hit");
            g.ApplyModifiedPropertiesWithoutUndo();
            guards++;
        }

        Transform parent = Object.FindFirstObjectByType<ExitZone>() != null ? Object.FindFirstObjectByType<ExitZone>().transform.parent : null;

        // ---- 3) Silah kutusu (depo)
        GameObject existingCrate = parent != null && parent.Find("WeaponCrate") != null ? parent.Find("WeaponCrate").gameObject : null;
        Vector2Int crateCell = existingCrate != null ? GridOf(existingCrate.transform.position)
                                                     : FreeCell(floor, walls, new Vector2Int(1, 9), 1, 8, 9, 17);
        GameObject crate = Find(parent, "WeaponCrate");
        crate.transform.position = World(crateCell);
        SpriteRenderer crateSr = Get<SpriteRenderer>(crate);
        crateSr.sprite = FirstSprite("Assets/_Project/Art/PNG/Tiles/tile_156.png");
        crateSr.color = new Color(0.85f, 0.95f, 1f);
        crateSr.sortingOrder = 3;
        BoxCollider2D solid = Get<BoxCollider2D>(crate);
        solid.size = new Vector2(0.85f, 0.85f);
        CircleCollider2D zone = Get<CircleCollider2D>(crate);
        zone.isTrigger = true;
        zone.radius = 1.2f;
        GameObject crateGlow = Glow(crate.transform, new Color(0.4f, 0.8f, 1f), 1.6f);
        WeaponCrate wc = Get<WeaponCrate>(crate);
        SerializedObject c = new SerializedObject(wc);
        c.FindProperty("sprite").objectReferenceValue = crateSr;
        c.FindProperty("glow").objectReferenceValue = crateGlow;
        c.FindProperty("openSfx").objectReferenceValue = Clip("crate_open");
        c.ApplyModifiedPropertiesWithoutUndo();
        // A* kutunun hücresini engel saysın: görünmez, collider'sız bir "blocker" tile
        Undo.RegisterCompleteObjectUndo(walls, "Crate blocker");
        walls.SetTile(Cell(crateCell), BlockerTile());

        // ---- 4) Susturucu (güvenlik ofisi)
        GameObject existingSilencer = parent != null && parent.Find("Silencer") != null ? parent.Find("Silencer").gameObject : null;
        Vector2Int silencerCell = existingSilencer != null ? GridOf(existingSilencer.transform.position)
                                                           : FreeCell(floor, walls, new Vector2Int(33, 1), 27, 38, 1, 8);
        GameObject silencer = Find(parent, "Silencer");
        silencer.transform.position = World(silencerCell);
        SpriteRenderer sil = Get<SpriteRenderer>(silencer);
        sil.sprite = FirstSprite("Assets/_Project/Art/PNG/weapon_silencer.png");
        sil.sortingOrder = 3;
        CircleCollider2D silCol = Get<CircleCollider2D>(silencer);
        silCol.isTrigger = true;
        silCol.radius = 0.45f;
        Pickup pickup = Get<Pickup>(silencer);
        SerializedObject p = new SerializedObject(pickup);
        p.FindProperty("type").enumValueIndex = (int)PickupType.Silencer;
        p.FindProperty("pickupSfx").objectReferenceValue = Clip("weapon_pickup");
        p.ApplyModifiedPropertiesWithoutUndo();
        Glow(silencer.transform, new Color(0.6f, 1f, 0.6f), 1.2f);

        // ---- 5) HUD: sağ altta silah göstergesi
        BuildHud(canvas.transform);

        // ---- 6) Bina alarmı (ceset bulununca herkes duyar)
        GameStateManager gm = Object.FindFirstObjectByType<GameStateManager>();
        if (gm != null)
        {
            AlarmSystem alarm = Get<AlarmSystem>(gm.gameObject);
            SerializedObject a = new SerializedObject(alarm);
            a.FindProperty("sirenSfx").objectReferenceValue = Clip("alarm_siren");
            a.ApplyModifiedPropertiesWithoutUndo();
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Debug.Log("Heist: Silahlar kuruldu. Kutu: hücre " + crateCell + ", susturucu: hücre " + silencerCell +
                  ", " + guards + " muhafıza can eklendi. Sahneyi kaydet (Cmd+S).");
    }

    // ---------------------------------------------------------------- HUD

    static void BuildHud(Transform canvas)
    {
        Transform panel = canvas.Find("WeaponPanel");
        if (panel == null)
        {
            GameObject go = new GameObject("WeaponPanel", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "WeaponPanel");
            go.transform.SetParent(canvas, false);
            panel = go.transform;
        }
        RectTransform pr = (RectTransform)panel;
        pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(1f, 0f);
        pr.anchoredPosition = new Vector2(-40f, 40f);
        pr.sizeDelta = new Vector2(800f, 200f);

        TextMeshProUGUI label = UiChild<TextMeshProUGUI>(panel, "Label");
        RectTransform lr = label.rectTransform;
        lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(1f, 0f);
        lr.anchoredPosition = Vector2.zero;
        lr.sizeDelta = new Vector2(800f, 80f);
        label.fontSize = 56;
        label.alignment = TextAlignmentOptions.BottomRight;
        label.richText = true;
        label.text = "KNIFE";
        label.raycastTarget = false;

        Image gun = UiChild<Image>(panel, "PistolIcon");
        Place(gun.rectTransform, new Vector2(0f, 95f), new Vector2(150f, 80f));
        gun.sprite = FirstSprite("Assets/_Project/Art/PNG/weapon_gun.png");
        gun.preserveAspect = true;
        gun.raycastTarget = false;

        Image knife = UiChild<Image>(panel, "KnifeIcon");
        Place(knife.rectTransform, new Vector2(-380f, 95f), new Vector2(150f, 60f));
        knife.sprite = FirstSprite("Assets/_Project/Art/Generated/knife_icon.png");
        knife.preserveAspect = true;
        knife.raycastTarget = false;

        Image sil = UiChild<Image>(panel, "SilencerIcon");
        Place(sil.rectTransform, new Vector2(-170f, 95f), new Vector2(190f, 80f));
        sil.sprite = FirstSprite("Assets/_Project/Art/PNG/weapon_silencer.png");
        sil.preserveAspect = true;
        sil.raycastTarget = false;

        WeaponHud hud = Get<WeaponHud>(panel.gameObject);
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("knifeIcon").objectReferenceValue = knife;
        so.FindProperty("pistolIcon").objectReferenceValue = gun;
        so.FindProperty("silencerIcon").objectReferenceValue = sil;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Place(RectTransform r, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1f, 0f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    static T UiChild<T>(Transform parent, string name) where T : Component
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.SetParent(parent, false);
            t = go.transform;
        }
        return Get<T>(t.gameObject);
    }

    // ---------------------------------------------------------------- prefab ve asset'ler

    static Bullet EnsurePlayerBullet()
    {
        const string path = "Assets/_Project/Prefab/PlayerBullet.prefab";
        Bullet existing = AssetDatabase.LoadAssetAtPath<Bullet>(path);
        if (existing != null) return existing;

        string spritePath = "Assets/_Project/Art/Generated/bullet.png";
        PrepareSprite(spritePath, 64);

        GameObject go = new GameObject("PlayerBullet");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = FirstSprite(spritePath);
        sr.color = new Color(0.8f, 0.95f, 1f);
        sr.sortingOrder = 6;
        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.08f;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Bullet b = go.AddComponent<Bullet>();
        SerializedObject so = new SerializedObject(b);
        so.FindProperty("speed").floatValue = 14f;
        so.FindProperty("hitMask").intValue = (1 << LayerMask.NameToLayer("Enemy")) | (1 << LayerMask.NameToLayer("Wall"));
        so.ApplyModifiedPropertiesWithoutUndo();
        Light2D l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = new Color(0.8f, 0.9f, 1f);
        l.intensity = 0.7f;
        l.pointLightInnerRadius = 0.05f;
        l.pointLightOuterRadius = 0.6f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Bullet>();
    }

    static TileBase BlockerTile()
    {
        const string path = "Assets/_Project/Art/Tiles/Generated/blocker.asset";
        Tile t = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (t != null) return t;
        t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = null;
        t.colliderType = Tile.ColliderType.None;
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    static void PrepareSprite(string path, int ppu)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null || (ti.textureType == TextureImporterType.Sprite && Mathf.Approximately(ti.spritePixelsPerUnit, ppu))) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spritePixelsPerUnit = ppu;
        ti.filterMode = FilterMode.Point;
        ti.SaveAndReimport();
    }

    static Sprite FirstSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + name + ".wav");

    // ---------------------------------------------------------------- sahne yardımcıları

    static Tilemap FindTilemap(string name) =>
        Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == name);

    /// <summary>Tercih edilen hücre boşsa onu, değilse verilen dikdörtgendeki ilk boş zemin hücresini döndürür.</summary>
    static Vector2Int FreeCell(Tilemap floor, Tilemap walls, Vector2Int preferred, int x0, int x1, int y0, int y1)
    {
        bool Free(Vector2Int q) => floor.HasTile(Cell(q)) && !walls.HasTile(Cell(q));
        if (Free(preferred)) return preferred;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (Free(new Vector2Int(x, y))) return new Vector2Int(x, y);
        return preferred;
    }

    static GameObject Find(Transform parent, string name)
    {
        Transform t = parent != null ? parent.Find(name) : null;
        GameObject go = t != null ? t.gameObject : GameObject.Find(name);
        if (go != null) return go;
        go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    static T Get<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }

    static GameObject Glow(Transform parent, Color color, float radius)
    {
        Transform t = parent.Find("Glow");
        if (t == null)
        {
            GameObject go = new GameObject("Glow");
            Undo.RegisterCreatedObjectUndo(go, "Glow");
            go.transform.SetParent(parent, false);
            t = go.transform;
        }
        t.localPosition = Vector3.zero;
        Light2D l = Get<Light2D>(t.gameObject);
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = 0.8f;
        l.pointLightInnerRadius = radius * 0.2f;
        l.pointLightOuterRadius = radius;
        l.falloffIntensity = 0.6f;
        return t.gameObject;
    }
}
