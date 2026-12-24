using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Editör aracı: Level02'ye lazer dışı engelleri ekler.
///  - Lazer alanına zikzak siperler (sandıklar)
///  - Cam kırıkları (NoisyFloor): lazer alanı, galeri, kasa kapısı önü
///  - 3 güvenlik kamerası: lazer alanı, galeri, kasa
///  - Ofiste sigorta kutusu: lazer alanındaki 6 lazeri ve kamerayı kapatır
/// Tekrar çalıştırılabilir (var olanları günceller).
/// </summary>
public static class HeistObstacleBuilder
{
    const int OffsetX = -4, OffsetY = 4;
    static Vector3Int Cell(Vector2Int p) => new Vector3Int(p.x + OffsetX, OffsetY - p.y, 0);
    static Vector3 World(Vector2Int p) => new Vector3(p.x + OffsetX + 0.5f, OffsetY - p.y + 0.5f, 0f);

    const string Gen = "Assets/_Project/Art/Generated/";
    const string Sfx = "Assets/_Project/Audio/Sfx/";

    // Lazer alanı (x 12..37, satır 11..19) içindeki zikzak siperler
    static readonly Vector2Int[] FieldCover =
    {
        new Vector2Int(17, 12), new Vector2Int(17, 13), new Vector2Int(21, 17), new Vector2Int(21, 18),
        new Vector2Int(26, 12), new Vector2Int(26, 13), new Vector2Int(29, 17), new Vector2Int(29, 18),
        new Vector2Int(33, 12), new Vector2Int(33, 13),
    };

    static readonly Vector2Int[] Glass =
    {
        // lazer alanı
        new Vector2Int(13, 18), new Vector2Int(14, 18), new Vector2Int(13, 19), new Vector2Int(14, 19),
        new Vector2Int(28, 14), new Vector2Int(29, 14), new Vector2Int(28, 15), new Vector2Int(29, 15), new Vector2Int(30, 15),
        // galeri ortası
        new Vector2Int(21, 5), new Vector2Int(22, 5), new Vector2Int(23, 5), new Vector2Int(24, 5), new Vector2Int(21, 6), new Vector2Int(22, 6),
        // kasa kapısı önü
        new Vector2Int(30, 25), new Vector2Int(31, 25), new Vector2Int(32, 25), new Vector2Int(33, 25),
        new Vector2Int(31, 24), new Vector2Int(32, 26), new Vector2Int(33, 26),
    };

    // (hücre, bakış açısı, tarama açısı)
    static readonly (Vector2Int cell, float facing, float sweep)[] Cameras =
    {
        (new Vector2Int(30, 11), -90f, 120f),   // lazer alanı, kuzey duvar
        (new Vector2Int(33, 9), 135f, 90f),     // galeri, sağ alt köşe
        (new Vector2Int(48, 23), 180f, 90f),    // kasa, doğu duvar
    };

    static readonly Vector2Int FuseCell = new Vector2Int(1, 5);   // ofis, batı duvar
    const int FieldX0 = 12, FieldX1 = 37, FieldY0 = 11, FieldY1 = 19;

    [MenuItem("Heist/Add Level 2 Obstacles (open Level02)")]
    static void Build()
    {
        if (SceneManager.GetActiveScene().name != "Level02")
        {
            EditorUtility.DisplayDialog("Heist", "Önce Level02 sahnesini aç.", "Tamam");
            return;
        }

        Tilemap floor = FindTilemap("Floor"), walls = FindTilemap("Walls");
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();
        if (floor == null || walls == null || player == null) return;

        foreach (string p in new[] { "security_camera.png", "fuse_box.png", "led.png" }) PrepareSprite(Gen + p, 64);
        foreach (string p in new[] { "tile_262", "tile_263", "tile_264" }) PrepareSprite("Assets/_Project/Art/PNG/Tiles/" + p + ".png", 64);

        TileBase crate = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/Generated/tile_129_solid.asset");
        TileBase blocker = BlockerTile();

        // 1) Siperler
        foreach (Vector2Int c in FieldCover) walls.SetTile(Cell(c), crate);

        // 2) Cam kırıkları
        Tilemap glass = NoisyTilemap(floor.transform.parent);
        glass.ClearAllTiles();
        TileBase[] shards = { MakeTile("tile_262"), MakeTile("tile_263"), MakeTile("tile_264") };
        for (int i = 0; i < Glass.Length; i++) glass.SetTile(Cell(Glass[i]), shards[i % shards.Length]);

        // 3) Kameralar
        Transform root = Root("Cameras");
        int wallLayer = LayerMask.NameToLayer("Wall");
        List<SecurityCamera> cams = new List<SecurityCamera>();
        for (int i = 0; i < Cameras.Length; i++)
        {
            var spec = Cameras[i];
            GameObject go = Child(root, "Camera" + (i + 1)).gameObject;
            go.transform.position = World(spec.cell);
            go.layer = LayerMask.NameToLayer("Enemy");
            BoxCollider2D col = Get<BoxCollider2D>(go);
            col.size = new Vector2(0.5f, 0.5f);

            Transform head = Child(go.transform, "Head");
            head.localPosition = Vector3.zero;
            head.rotation = Quaternion.Euler(0f, 0f, spec.facing);

            Transform bodyT = Child(head, "Body");
            bodyT.localPosition = new Vector3(0.05f, 0f, 0f);
            SpriteRenderer body = Get<SpriteRenderer>(bodyT.gameObject);
            body.sprite = FirstSprite(Gen + "security_camera.png");
            body.sortingOrder = 6;

            Transform coneT = Child(head, "Cone");
            coneT.localPosition = Vector3.zero;
            coneT.localRotation = Quaternion.Euler(0f, 0f, -90f);
            Light2D cone = Get<Light2D>(coneT.gameObject);
            cone.lightType = Light2D.LightType.Point;
            cone.intensity = 1f;
            cone.falloffIntensity = 0.6f;
            cone.shadowsEnabled = true;
            cone.shadowIntensity = 0.9f;

            SecurityCamera cam = Get<SecurityCamera>(go);
            SerializedObject so = new SerializedObject(cam);
            so.FindProperty("head").objectReferenceValue = head;
            so.FindProperty("coneLight").objectReferenceValue = cone;
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("player").objectReferenceValue = player.transform;
            so.FindProperty("obstacleMask").intValue = 1 << wallLayer;
            so.FindProperty("sweepAngle").floatValue = spec.sweep;
            so.FindProperty("spottedSfx").objectReferenceValue = Clip("camera_spotted");
            so.FindProperty("breakSfx").objectReferenceValue = Clip("camera_break");
            so.ApplyModifiedPropertiesWithoutUndo();

            walls.SetTile(Cell(spec.cell), blocker);   // A* bu hücreden geçmesin
            cams.Add(cam);
        }

        // 4) Sigorta kutusu (ofis) → lazer alanındaki lazerler + lazer alanı kamerası
        GameObject fuse = Child(Root("Devices"), "FuseBox").gameObject;
        fuse.transform.position = World(FuseCell);
        SpriteRenderer fsr = Get<SpriteRenderer>(fuse);
        fsr.sprite = FirstSprite(Gen + "fuse_box.png");
        fsr.sortingOrder = 3;
        Get<BoxCollider2D>(fuse).size = new Vector2(0.55f, 0.6f);
        CircleCollider2D zone = Get<CircleCollider2D>(fuse);
        zone.isTrigger = true;
        zone.radius = 1.1f;

        Transform ledT = Child(fuse.transform, "LED");
        ledT.localPosition = new Vector3(0.125f, 0.2f, 0f);
        SpriteRenderer led = Get<SpriteRenderer>(ledT.gameObject);
        led.sprite = FirstSprite(Gen + "led.png");
        led.color = new Color(0.25f, 1f, 0.35f);
        led.sortingOrder = 4;

        Transform fuseGlow = Child(fuse.transform, "Glow");
        Light2D fg = Get<Light2D>(fuseGlow.gameObject);
        fg.lightType = Light2D.LightType.Point;
        fg.color = new Color(1f, 0.85f, 0.3f);
        fg.intensity = 0.7f;
        fg.pointLightOuterRadius = 1.4f;
        fg.pointLightInnerRadius = 0.2f;

        List<MonoBehaviour> devices = new List<MonoBehaviour>();
        foreach (LaserTrap laser in Object.FindObjectsByType<LaserTrap>(FindObjectsSortMode.None))
            if (InField(laser.transform.position)) devices.Add(laser);
        devices.Add(cams[0]);

        FuseBox box = Get<FuseBox>(fuse);
        SerializedObject f = new SerializedObject(box);
        SerializedProperty arr = f.FindProperty("devices");
        arr.arraySize = devices.Count;
        for (int i = 0; i < devices.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = devices[i];
        f.FindProperty("led").objectReferenceValue = led;
        f.FindProperty("powerDownSfx").objectReferenceValue = Clip("power_down");
        f.ApplyModifiedPropertiesWithoutUndo();
        walls.SetTile(Cell(FuseCell), blocker);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Heist: Level02 engelleri eklendi: " + FieldCover.Length + " siper, " + Glass.Length + " cam, " +
                  Cameras.Length + " kamera, sigorta kutusu (" + (devices.Count - 1) + " lazer + 1 kamera). Sahneyi kaydet (Cmd+S).");
    }

    static bool InField(Vector3 world)
    {
        int x = Mathf.FloorToInt(world.x) - OffsetX;
        int y = OffsetY - Mathf.FloorToInt(world.y);
        return x >= FieldX0 && x <= FieldX1 && y >= FieldY0 && y <= FieldY1;
    }

    // ---------------------------------------------------------------- yardımcılar

    static Tilemap NoisyTilemap(Transform grid)
    {
        Tilemap t = FindTilemap("NoisyFloor");
        if (t == null)
        {
            GameObject go = new GameObject("NoisyFloor", typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid, false);
            go.GetComponent<TilemapRenderer>().sortingOrder = 1;
            t = go.GetComponent<Tilemap>();
        }
        NoisyFloor nf = Get<NoisyFloor>(t.gameObject);
        SerializedObject so = new SerializedObject(nf);
        so.FindProperty("crunchSfx").objectReferenceValue = Clip("glass_crunch");
        so.ApplyModifiedPropertiesWithoutUndo();
        return t;
    }

    static TileBase MakeTile(string png)
    {
        string path = "Assets/_Project/Art/Tiles/Generated/" + png + ".asset";
        Tile t = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (t != null) return t;
        t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = FirstSprite("Assets/_Project/Art/PNG/Tiles/" + png + ".png");
        t.colliderType = Tile.ColliderType.None;
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    static TileBase BlockerTile()
    {
        const string path = "Assets/_Project/Art/Tiles/Generated/blocker.asset";
        Tile t = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (t != null) return t;
        t = ScriptableObject.CreateInstance<Tile>();
        t.colliderType = Tile.ColliderType.None;
        AssetDatabase.CreateAsset(t, path);
        return t;
    }

    static void PrepareSprite(string path, int ppu)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null || (ti.textureType == TextureImporterType.Sprite && Mathf.Approximately(ti.spritePixelsPerUnit, ppu))) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.filterMode = FilterMode.Point;
        ti.SaveAndReimport();
    }

    static Sprite FirstSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + name + ".wav");

    static Tilemap FindTilemap(string name) =>
        Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == name);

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
}
