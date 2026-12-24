using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Editör aracı: Level02'yi eşyalarla doldurur ve yeni mekanikleri kurar.
///  - Mobilya, raf, kasa, varil, halı (engeller Walls'a, süsler Decor'a, halılar Floor'a boyanır)
///  - Saklanma dolapları, duman bombası ve et (PlayerGadgets), koku izi (ScentTrail), HUD satırı
///  - Bekçi köpeği: DogNose ve DogBrain scriptleri projede varsa sahneye konur ve bağlanır
/// Tekrar çalıştırılabilir: var olan nesneleri günceller, kopya oluşturmaz.
/// </summary>
public static class HeistLevel2Extras
{
    const int OffsetX = -4, OffsetY = 4;   // diğer Heist araçlarıyla aynı ızgara
    static Vector3Int Cell(Vector2Int p) => new Vector3Int(p.x + OffsetX, OffsetY - p.y, 0);
    static Vector3 World(Vector2Int p) => new Vector3(p.x + OffsetX + 0.5f, OffsetY - p.y + 0.5f, 0f);

    const string Furniture = "Assets/_Project/Art/Furniture/furniture_";
    const string Gen = "Assets/_Project/Art/Generated/";
    const string Sfx = "Assets/_Project/Audio/Sfx/";
    const string TileDir = "Assets/_Project/Art/Tiles/Furniture";

    // "karo adı" -> "x,y x,y ..." (ızgara hücreleri)
    static readonly Dictionary<string, string> Solids = new Dictionary<string, string>
    {
        { "507", "5,4 9,4 5,6 9,6 41,1" },
        { "508", "6,4 10,4 6,6 10,6 42,1" },
        { "509", "7,4 11,4 7,6 11,6 43,1" },
        { "501", "5,1 20,9 45,9" },
        { "502", "6,1 21,9 46,9" },
        { "503", "7,1 22,9 47,9" },
        { "159", "9,1 21,8" },
        { "160", "10,1 22,8" },
        { "183", "14,1 1,9 14,9 22,1 20,1 35,1 48,9 35,9 33,28 33,23" },
        { "474", "8,9" },
        { "475", "9,9" },
        { "476", "10,9" },
        { "447", "29,4" },
        { "448", "30,4" },
        { "449", "31,4" },
        { "506", "30,6" },
        { "safe", "21,3 36,21 37,21 38,21 40,21 41,21 43,21 44,21 46,21 35,30 36,30 38,30 39,30" },
        { "gold_stack", "22,3 39,21 42,21 45,21 37,30 48,26" },
        { "342", "24,3" },
        { "480", "36,1 41,30" },
        { "481", "37,1 42,30" },
        { "482", "38,1 43,30" },
        { "server_rack", "38,9 39,9 20,11 21,11 28,11 41,12 41,13 41,17 41,18 44,12 44,13 44,17 44,18 44,14 41,11 44,19 48,13 48,14 39,11" },
        { "452", "46,1 48,18" },
        { "barrel", "10,11 9,11 1,18 1,19 10,19 13,12 12,11 37,11 37,19 25,18 33,17 1,21 2,21 1,22 13,21 14,21 14,30 6,26 16,28 17,28 31,28" },
        { "156", "1,15 7,12 21,14 25,17 36,12 17,16 30,19 10,21 1,25 1,26 7,26 14,29 12,24 23,23 20,28 30,23" },
    };

    static readonly Dictionary<string, string> Decorations = new Dictionary<string, string>
    {
        { "535", "6,4 10,4 42,1" },
        { "536", "6,6 10,6" },
        { "529", "6,5 10,5 6,7 10,7 36,2 37,2 38,2 42,2" },
        { "537", "36,1 37,1 38,1" },
        { "320", "8,28" },
        { "157", "3,22" },
    };

    static readonly Dictionary<string, string> Rugs = new Dictionary<string, string>
    {
        { "370", "29,3" },
        { "371", "30,3" },
        { "372", "31,3" },
        { "397", "29,4 29,5 29,6" },
        { "398", "30,4 30,5 30,6" },
        { "399", "31,4 31,5 31,6" },
        { "424", "29,7" },
        { "425", "30,7" },
        { "426", "31,7" },
        { "373", "40,24" },
        { "374", "41,24 42,24" },
        { "375", "43,24" },
        { "400", "40,25 40,26" },
        { "401", "41,25 42,25 41,26 42,26" },
        { "402", "43,25 43,26" },
        { "427", "40,27" },
        { "428", "41,27 42,27" },
        { "429", "43,27" },
    };

    static readonly Vector2Int[] RemovedCrates = { new Vector2Int(40, 4), new Vector2Int(40, 3) };   // muhafızın çapraz rotasına değiyordu
    static readonly Vector2Int[] Lockers = { new Vector2Int(14, 23), new Vector2Int(1, 7), new Vector2Int(33, 3), new Vector2Int(13, 16), new Vector2Int(48, 19), new Vector2Int(18, 28), new Vector2Int(35, 28) };
    static readonly Vector2Int[] SmokePickups = { new Vector2Int(11, 29), new Vector2Int(8, 3) };
    static readonly Vector2Int[] MeatPickups = { new Vector2Int(2, 29), new Vector2Int(8, 17) };
    static readonly Vector2Int[] DogRoute = { new Vector2Int(24, 9), new Vector2Int(24, 18) };

    [MenuItem("Heist/Add Level 2 Extras (open Level02)")]
    static void Build()
    {
        if (SceneManager.GetActiveScene().name != "Level02")
        {
            EditorUtility.DisplayDialog("Heist", "Önce Level02 sahnesini aç.", "Tamam");
            return;
        }

        Tilemap floor = FindTilemap("Floor"), walls = FindTilemap("Walls"), decor = FindTilemap("Decor");
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();
        HudController hud = Object.FindFirstObjectByType<HudController>();
        if (floor == null || walls == null || decor == null || player == null || hud == null)
        {
            EditorUtility.DisplayDialog("Heist", "Floor, Walls, Decor, Player veya HUD bulunamadı.", "Tamam");
            return;
        }

        // ---- 1) Eşyalar
        foreach (Vector2Int c in RemovedCrates) walls.SetTile(Cell(c), null);
        Paint(walls, Solids, true);
        Paint(decor, Decorations, false);
        Paint(floor, Rugs, false);

        // ---- 2) Dolaplar
        Transform lockerRoot = Root("Lockers");
        for (int i = 0; i < Lockers.Length; i++) BuildLocker(lockerRoot, "Locker" + (i + 1), Lockers[i], walls);

        // ---- 3) Oyuncu: malzemeler ve koku izi
        PlayerGadgets gadgets = Get<PlayerGadgets>(player.gameObject);
        SerializedObject g = new SerializedObject(gadgets);
        g.FindProperty("movement").objectReferenceValue = player;
        g.FindProperty("wallMask").intValue = 1 << LayerMask.NameToLayer("Wall");
        g.FindProperty("smokeBombSprite").objectReferenceValue = LoadSprite(Gen + "smoke_bomb.png", FilterMode.Bilinear);
        g.FindProperty("smokePuffSprite").objectReferenceValue = LoadSprite(Gen + "smoke_puff.png", FilterMode.Bilinear);
        g.FindProperty("meatSprite").objectReferenceValue = LoadSprite(Gen + "meat.png", FilterMode.Bilinear);
        g.FindProperty("throwSfx").objectReferenceValue = Clip("coin_throw");
        g.FindProperty("smokeSfx").objectReferenceValue = Clip("smoke_hiss");
        g.ApplyModifiedPropertiesWithoutUndo();

        ScentTrail scent = Get<ScentTrail>(player.gameObject);
        SerializedObject sc = new SerializedObject(scent);
        sc.FindProperty("movement").objectReferenceValue = player;
        sc.FindProperty("dotSprite").objectReferenceValue = LoadSprite(Gen + "scent_dot.png", FilterMode.Bilinear);
        sc.ApplyModifiedPropertiesWithoutUndo();

        // ---- 4) Yerdeki malzemeler
        Transform items = Root("GadgetPickups");
        for (int i = 0; i < SmokePickups.Length; i++)
            BuildPickup(items, "SmokePickup" + (i + 1), SmokePickups[i], PickupType.Smoke, "smoke_bomb.png", new Color(0.8f, 0.9f, 1f));
        for (int i = 0; i < MeatPickups.Length; i++)
            BuildPickup(items, "MeatPickup" + (i + 1), MeatPickups[i], PickupType.Meat, "meat.png", new Color(1f, 0.55f, 0.45f));

        BuildHud(hud.transform);

        // ---- 5) Köpek
        string dogResult = BuildDog(player);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Heist: Level02 eklentileri kuruldu (" + Lockers.Length + " dolap, " +
                  (SmokePickups.Length + MeatPickups.Length) + " malzeme). " + dogResult + " Sahneyi kaydet (Cmd+S).");
    }

    // ---------------------------------------------------------------- eşya

    static void Paint(Tilemap map, Dictionary<string, string> layout, bool solid)
    {
        foreach (var entry in layout)
        {
            TileBase tile = MakeTile(entry.Key, solid);
            foreach (string pair in entry.Value.Split(' '))
            {
                string[] xy = pair.Split(',');
                map.SetTile(Cell(new Vector2Int(int.Parse(xy[0]), int.Parse(xy[1]))), tile);
            }
        }
    }

    static TileBase MakeTile(string name, bool solid)
    {
        if (!AssetDatabase.IsValidFolder(TileDir)) AssetDatabase.CreateFolder("Assets/_Project/Art/Tiles", "Furniture");
        string path = TileDir + "/" + name + (solid ? "_solid" : "") + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile != null) return tile;

        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = LoadSprite(Furniture + name + ".png", FilterMode.Point);
        tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    // ---------------------------------------------------------------- dolap

    static void BuildLocker(Transform root, string name, Vector2Int cell, Tilemap walls)
    {
        GameObject go = Child(root, name).gameObject;
        go.transform.position = World(cell);

        CircleCollider2D zone = Get<CircleCollider2D>(go);
        zone.isTrigger = true;
        zone.radius = 1.15f;

        GameObject body = Child(go.transform, "Body").gameObject;
        body.layer = LayerMask.NameToLayer("Wall");      // görme ışını dolaba çarpar
        SpriteRenderer sr = Get<SpriteRenderer>(body);
        sr.sprite = LoadSprite(Gen + "locker.png", FilterMode.Bilinear);
        sr.sortingOrder = 3;
        Get<BoxCollider2D>(body).size = new Vector2(0.95f, 0.95f);

        Glow(go.transform, new Color(0.45f, 0.85f, 1f), 1.3f, 0.5f);

        SerializedObject so = new SerializedObject(Get<HidingSpot>(go));
        so.FindProperty("sprite").objectReferenceValue = sr;
        so.FindProperty("doorSfx").objectReferenceValue = Clip("locker");
        so.ApplyModifiedPropertiesWithoutUndo();

        // Görünmez blocker karo: A* dolabın içinden yol çizmesin
        walls.SetTile(Cell(cell), AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/Generated/blocker.asset"));
    }

    // ---------------------------------------------------------------- malzeme ve HUD

    static void BuildPickup(Transform root, string name, Vector2Int cell, PickupType type, string sprite, Color glow)
    {
        GameObject go = Child(root, name).gameObject;
        go.transform.position = World(cell);
        SpriteRenderer sr = Get<SpriteRenderer>(go);
        sr.sprite = LoadSprite(Gen + sprite, FilterMode.Bilinear);
        sr.sortingOrder = 3;
        CircleCollider2D col = Get<CircleCollider2D>(go);
        col.isTrigger = true;
        col.radius = 0.4f;
        SerializedObject so = new SerializedObject(Get<Pickup>(go));
        so.FindProperty("type").enumValueIndex = (int)type;
        so.FindProperty("value").intValue = 1;
        so.FindProperty("pickupSfx").objectReferenceValue = Clip("weapon_pickup");
        so.ApplyModifiedPropertiesWithoutUndo();
        Glow(go.transform, glow, 1.2f, 0.7f);
    }

    static void BuildHud(Transform canvas)
    {
        Transform t = canvas.Find("GadgetText");
        if (t == null)
        {
            t = new GameObject("GadgetText", typeof(RectTransform)).transform;
            t.SetParent(canvas, false);
            t.SetSiblingIndex(0);      // panellerin altında kalsın
        }
        TextMeshProUGUI label = Get<TextMeshProUGUI>(t.gameObject);
        label.fontSize = 36;
        label.alignment = TextAlignmentOptions.TopLeft;
        label.raycastTarget = false;
        label.text = "[G] Smoke 1   [R] Meat 1";
        RectTransform r = label.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(40f, -220f);
        r.sizeDelta = new Vector2(700f, 60f);

        SerializedObject so = new SerializedObject(Get<GadgetHud>(t.gameObject));
        so.FindProperty("label").objectReferenceValue = label;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- köpek

    static string BuildDog(PlayerMovement player)
    {
        System.Type noseType = System.Type.GetType("DogNose, Assembly-CSharp");
        System.Type brainType = System.Type.GetType("DogBrain, Assembly-CSharp");
        if (noseType == null || brainType == null)
            return "Köpek henüz yok: DogNose.cs ve DogBrain.cs'i yazınca bu komutu tekrar çalıştır.";

        GameObject dog = GameObject.Find("GuardDog");
        if (dog == null) dog = new GameObject("GuardDog");
        dog.transform.position = World(DogRoute[0]);
        dog.layer = LayerMask.NameToLayer("Enemy");

        Rigidbody2D rb = Get<Rigidbody2D>(dog);
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Get<CircleCollider2D>(dog).radius = 0.28f;

        // Görünüm: Visual döner, altındaki sprite koşma kareleriyle oynar
        Transform visual = Child(dog.transform, "Visual");
        SpriteRenderer sr = Get<SpriteRenderer>(Child(visual, "Sprite").gameObject);
        Sprite[] frames = Enumerable.Range(1, 4).Select(i => LoadSprite(Gen + "dog_" + i + ".png", FilterMode.Bilinear)).ToArray();
        sr.sprite = frames[1];
        sr.sortingOrder = 5;
        SerializedObject flip = new SerializedObject(Get<SpriteFlipbook>(dog));
        flip.FindProperty("body").objectReferenceValue = rb;
        flip.FindProperty("target").objectReferenceValue = sr;
        SetArray(flip.FindProperty("frames"), frames);
        flip.ApplyModifiedPropertiesWithoutUndo();

        // Devriye rotası
        Transform route = Child(Root("PatrolRoutes"), "Route_Dog");
        Transform[] points = new Transform[DogRoute.Length];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = Child(route, "WP" + (i + 1));
            points[i].position = World(DogRoute[i]);
        }

        GuardStats stats = DogStats();

        GuardPatrol patrol = Get<GuardPatrol>(dog);
        SerializedObject pa = new SerializedObject(patrol);
        pa.FindProperty("stats").objectReferenceValue = stats;
        pa.FindProperty("visual").objectReferenceValue = visual;
        SetArray(pa.FindProperty("waypoints"), points);
        pa.ApplyModifiedPropertiesWithoutUndo();

        GuardVision vision = Get<GuardVision>(dog);
        SerializedObject vi = new SerializedObject(vision);
        vi.FindProperty("stats").objectReferenceValue = stats;
        vi.FindProperty("player").objectReferenceValue = player.transform;
        vi.FindProperty("visual").objectReferenceValue = visual;
        vi.FindProperty("obstacleMask").intValue = 1 << LayerMask.NameToLayer("Wall");
        vi.ApplyModifiedPropertiesWithoutUndo();

        DogBark bark = Get<DogBark>(dog);
        SerializedObject ba = new SerializedObject(bark);
        ba.FindProperty("barkSfx").objectReferenceValue = Clip("dog_bark");
        ba.ApplyModifiedPropertiesWithoutUndo();

        // "!" ikonu
        Transform icon = dog.transform.Find("AlertIcon");
        if (icon == null)
        {
            icon = new GameObject("AlertIcon", typeof(RectTransform)).transform;
            icon.SetParent(dog.transform, false);
        }
        icon.localPosition = new Vector3(0f, 0.8f, 0f);
        TextMeshPro tmp = Get<TextMeshPro>(icon.gameObject);
        tmp.text = "!";
        tmp.fontSize = 8f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.3f, 0.2f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.sortingOrder = 50;
        SerializedObject al = new SerializedObject(Get<AlertIcon>(dog));
        al.FindProperty("vision").objectReferenceValue = vision;
        al.FindProperty("icon").objectReferenceValue = icon.gameObject;
        al.ApplyModifiedPropertiesWithoutUndo();

        // Öğrencinin yazdığı AI bileşenleri: alan adı eşleşenleri bağla
        Component nose = GetByType(dog, noseType);
        Component brain = GetByType(dog, brainType);
        SerializedObject b = new SerializedObject(brain);
        List<string> missing = new List<string>();
        Wire(b, "pathfinder", Object.FindFirstObjectByType<GridPathfinder>(), missing);
        Wire(b, "playerHealth", player.GetComponent<PlayerHealth>(), missing);
        Wire(b, "stats", stats, missing);
        Wire(b, "patrol", patrol, missing);
        Wire(b, "vision", vision, missing);
        Wire(b, "nose", nose, missing);
        Wire(b, "bark", bark, missing);
        Wire(b, "player", player.transform, missing);
        Wire(b, "visual", visual, missing);
        b.ApplyModifiedPropertiesWithoutUndo();

        Glow(dog.transform, new Color(1f, 0.75f, 0.45f), 1.6f, 0.5f);

        return missing.Count == 0
            ? "Köpek hazır."
            : "Köpek kondu ama DogBrain'de şu alanlar yok: " + string.Join(", ", missing) + ".";
    }

    static GuardStats DogStats()
    {
        const string path = "Assets/_Project/ScriptableObjects/GuardStats_Dog.asset";
        GuardStats s = AssetDatabase.LoadAssetAtPath<GuardStats>(path);
        if (s != null) return s;
        s = ScriptableObject.CreateInstance<GuardStats>();
        s.patrolSpeed = 1.8f;
        s.waypointWaitTime = 1.5f;
        s.arriveDistance = 0.15f;
        s.viewDistance = 3.5f;
        s.viewAngle = 140f;
        s.investigateSpeed = 3.8f;   // iz sürme
        s.chaseSpeed = 5f;           // oyuncunun yürüyüşünden hızlı, koşusundan yavaş
        s.catchDistance = 0.8f;      // ısırma mesafesi
        AssetDatabase.CreateAsset(s, path);
        return s;
    }

    // ---------------------------------------------------------------- yardımcılar

    static void Wire(SerializedObject so, string field, Object value, List<string> missing)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null) missing.Add(field);
        else p.objectReferenceValue = value;
    }

    static void SetArray(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static Sprite LoadSprite(string path, FilterMode filter)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single ||
                           ti.spritePixelsPerUnit != 64f || ti.filterMode != filter))
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 64f;
            ti.filterMode = filter;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + name + ".wav");

    static Tilemap FindTilemap(string name) =>
        Object.FindObjectsByType<Tilemap>().FirstOrDefault(t => t.name == name);

    static Transform Root(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.transform : new GameObject(name).transform;
    }

    static Transform Child(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null) return t;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static T Get<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static Component GetByType(GameObject go, System.Type type)
    {
        Component c = go.GetComponent(type);
        return c != null ? c : go.AddComponent(type);
    }

    static void Glow(Transform parent, Color color, float radius, float intensity)
    {
        Light2D l = Get<Light2D>(Child(parent, "Glow").gameObject);
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightInnerRadius = radius * 0.2f;
        l.pointLightOuterRadius = radius;
        l.falloffIntensity = 0.6f;
    }
}
