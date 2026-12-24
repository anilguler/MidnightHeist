using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Editör aracı: Level01 için büyük haritayı (7 bölge) Floor ve Walls tilemap'lerine çizer,
/// nesneleri (oyuncu, muhafız, devriye noktaları, kart, kapı, çıkış, ganimet, para, lazer) yerleştirir.
/// Kullanım: Level01'i aç → Heist > Build Big Level → Cmd+S. Ctrl/Cmd+Z ile geri alınabilir.
/// Harita satırları aşağıda: satır 0 en üst, her karakter bir hücre.
/// </summary>
public static class HeistLevelBuilder
{
    // Zemin:  . taş (giriş/hol)  w ahşap (güvenlik)  b depo  c koridor  l açık ahşap (uyuyan)  o turuncu (kasa)
    static readonly string[] FloorRows =
    {
        "                                        ",
        " ........ ................ wwwwwwwwwwww ",
        " ........ ................ wwwwwwwwwwww ",
        " ......................... wwwwwwwwwwww ",
        " ......................... wwwwwwwwwwww ",
        " ........ ................wwwwwwwwwwwww ",
        " ........ ................wwwwwwwwwwwww ",
        " ........ ................ wwwwwwwwwwww ",
        "    bb    ................ wwwwwwwwwwww ",
        " bbbbbbbb ................              ",
        " bbbbbbbb ................ llllllllllll ",
        " bbbbbbbb ................ llllllllllll ",
        " bbbbbbbb             ..   llllllllllll ",
        " bbbbbbbb ccccccccccc..... llllllllllll ",
        " bbbbbbbbcccccccccccc.....lllllllllllll ",
        " bbbbbbbb ccccccccccc..... llllllllllll ",
        " bbbbbbbb              o                ",
        " bbbbbbbb         oooooooooooooo        ",
        "                  oooooooooooooo        ",
        "                  oooooooooooooo        ",
        "                  oooooooooooooo        ",
        "                  oooooooooooooo        ",
        "                  oooooooooooooo        ",
        "                                        "
    };

    // Engeller (Walls tilemap'ine): # sütun  x sandık  p bitki. Dış duvarlar otomatik çizilir.
    static readonly string[] CoverRows =
    {
        "                                        ",
        "          p              p              ",
        "                                        ",
        "                              x         ",
        "             ##     ##        x         ",
        "             ##     ##                  ",
        "                                  xx    ",
        "                                        ",
        "             ##     ##                  ",
        "             ##     ##                  ",
        "   xx                                   ",
        "          p                             ",
        "      x                        x        ",
        "      x                        x        ",
        "  xx                                    ",
        "                                        ",
        "      xx                                ",
        "                                        ",
        "                                        ",
        "                     xx    xx           ",
        "                                        ",
        "                                        ",
        "                                        ",
        "                                        "
    };

    const int OffsetX = -4, OffsetY = 4;
    const string TileDir = "Assets/_Project/Art/Tiles/";
    const string GenDir = "Assets/_Project/Art/Tiles/Generated/";

    static Vector3Int Cell(Vector2Int p) => new Vector3Int(p.x + OffsetX, OffsetY - p.y, 0);
    static Vector3 World(Vector2Int p) => new Vector3(p.x + OffsetX + 0.5f, OffsetY - p.y + 0.5f, 0f);

    static readonly Vector2Int PlayerStart = new Vector2Int(3, 3);
    static readonly Vector2Int GuardStart = new Vector2Int(17, 2);
    static readonly Vector2Int[] Waypoints = { new Vector2Int(17, 2), new Vector2Int(23, 2), new Vector2Int(23, 10), new Vector2Int(17, 10) };
    static readonly Vector2Int KeycardPos = new Vector2Int(37, 2);
    static readonly Vector2Int DoorPos = new Vector2Int(23, 16);
    static readonly Vector2Int ExitPos = new Vector2Int(31, 21);
    static readonly Vector2Int SleeperPos = new Vector2Int(35, 12);
    static readonly Vector2Int[] LaserPos = { new Vector2Int(13, 14), new Vector2Int(16, 14), new Vector2Int(19, 14) };
    static readonly Vector2Int[] CoinPos = { new Vector2Int(7, 9), new Vector2Int(1, 12), new Vector2Int(28, 8) };
    static readonly (Vector2Int pos, int value)[] LootPos =
    {
        (new Vector2Int(1, 17), 100), (new Vector2Int(37, 10), 200), (new Vector2Int(37, 15), 200), (new Vector2Int(19, 22), 300), (new Vector2Int(25, 21), 300), (new Vector2Int(29, 18), 300)
    };

    [MenuItem("Heist/Build Big Level (open Level01)")]
    static void Build()
    {
        Tilemap floor = FindTilemap("Floor");
        Tilemap walls = FindTilemap("Walls");
        if (floor == null || walls == null)
        {
            EditorUtility.DisplayDialog("Heist", "Floor ve Walls tilemap'leri bulunamadı. Level01 sahnesini aç.", "Tamam");
            return;
        }
        if (!EditorUtility.DisplayDialog("Heist", "Mevcut harita silinip büyük harita çizilecek. Devam?", "Çiz", "Vazgeç"))
            return;

        Undo.SetCurrentGroupName("Build Big Level");
        int group = Undo.GetCurrentGroup();

        var floorTiles = new Dictionary<char, TileBase>
        {
            { '.', LoadTile(TileDir + "tile_07_0.asset") ?? MakeTile("tile_07", false) },
            { 'w', MakeTile("tile_42", false) },
            { 'b', MakeTile("tile_349", false) },
            { 'c', MakeTile("tile_10", false) },
            { 'l', MakeTile("tile_96", false) },
            { 'o', MakeTile("tile_13", false) },
        };
        TileBase wallTile = LoadTile(TileDir + "tile_86_0.asset") ?? MakeTile("tile_86", true);
        var coverTiles = new Dictionary<char, TileBase>
        {
            { '#', wallTile },
            { 'x', MakeTile("tile_129", true) },
            { 'p', MakeTile("tile_183", true) },
        };

        // ---- tilemap'ler
        Undo.RegisterCompleteObjectUndo(new Object[] { floor, walls }, "Build Big Level");
        floor.ClearAllTiles();
        walls.ClearAllTiles();

        int h = FloorRows.Length, w = FloorRows[0].Length;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var p = new Vector2Int(x, y);
            char f = FloorRows[y][x];
            char c = CoverRows[y][x];
            if (f != ' ') floor.SetTile(Cell(p), floorTiles[f]);
            if (c != ' ') walls.SetTile(Cell(p), coverTiles[c]);
            else if (f == ' ' && TouchesFloor(x, y)) walls.SetTile(Cell(p), wallTile);
        }
        floor.CompressBounds();
        walls.CompressBounds();

        // ---- oyuncu ve muhafız
        Move(Object.FindFirstObjectByType<PlayerMovement>(), PlayerStart);

        GuardPatrol patrol = Object.FindFirstObjectByType<GuardPatrol>();
        if (patrol != null)
        {
            Move(patrol, GuardStart);
            SerializedProperty wps = new SerializedObject(patrol).FindProperty("waypoints");
            for (int i = 0; i < wps.arraySize && i < Waypoints.Length; i++)
                Move(wps.GetArrayElementAtIndex(i).objectReferenceValue as Transform, Waypoints[i]);
        }

        // ---- kapı, çıkış, kart
        Move(Object.FindFirstObjectByType<Door>(), DoorPos);
        Move(Object.FindFirstObjectByType<ExitZone>(), ExitPos);

        List<Pickup> pickups = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.InstanceID).ToList();
        Pickup keycard = pickups.FirstOrDefault(p => TypeOf(p) == PickupType.Keycard);
        Move(keycard, KeycardPos);

        // ---- ganimetler (eksikse mevcut ganimetten kopyalanır)
        List<Pickup> loot = pickups.Where(p => TypeOf(p) == PickupType.Loot).ToList();
        if (loot.Count > 0)
        {
            while (loot.Count < LootPos.Length) loot.Add(Duplicate(loot[0], "Loot (" + loot.Count + ")"));
            for (int i = 0; i < LootPos.Length; i++)
            {
                Move(loot[i], LootPos[i].pos);
                SetInt(loot[i], "value", LootPos[i].value);
            }

            // ---- para paketleri (Coin pickup)
            List<Pickup> coins = pickups.Where(p => TypeOf(p) == PickupType.Coin).ToList();
            Sprite coinSprite = CoinSprite();
            while (coins.Count < CoinPos.Length)
            {
                Pickup c = Duplicate(loot[0], "CoinPickup (" + coins.Count + ")");
                SerializedObject so = new SerializedObject(c);
                so.FindProperty("type").enumValueIndex = (int)PickupType.Coin;
                so.FindProperty("value").intValue = 2;
                so.ApplyModifiedProperties();
                SpriteRenderer sr = c.GetComponentInChildren<SpriteRenderer>();
                if (sr != null && coinSprite != null) { Undo.RecordObject(sr, "Coin sprite"); sr.sprite = coinSprite; sr.color = Color.white; }
                coins.Add(c);
            }
            for (int i = 0; i < CoinPos.Length; i++) Move(coins[i], CoinPos[i]);
        }

        // ---- lazerler
        BuildLasers(keycard != null ? keycard.transform.parent : null);

        // ---- uyuyan bekçi için işaret (Aşama 10'da kullanılacak)
        GameObject spot = GameObject.Find("SleeperSpot");
        if (spot == null) { spot = new GameObject("SleeperSpot"); Undo.RegisterCreatedObjectUndo(spot, "SleeperSpot"); }
        spot.transform.position = World(SleeperPos);

        // ---- kamera oyuncuya
        if (Camera.main != null)
        {
            Undo.RecordObject(Camera.main.transform, "Camera");
            Vector3 pp = World(PlayerStart);
            Camera.main.transform.position = new Vector3(pp.x, pp.y, Camera.main.transform.position.z);
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(floor.gameObject.scene);
        Debug.Log("Heist: Büyük harita çizildi. Sahneyi kaydet (Cmd+S). Geri almak için Cmd+Z.");
    }

    // ---------------------------------------------------------------- lazer

    static void BuildLasers(Transform parent)
    {
        Sprite beamSprite = LoadSprite("Assets/_Project/Art/Generated/laser_beam.png", 64, FilterMode.Bilinear);
        AudioClip alarm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Sfx/laser_alarm.wav");
        List<LaserTrap> lasers = Object.FindObjectsByType<LaserTrap>(FindObjectsSortMode.InstanceID).ToList();

        for (int i = 0; i < LaserPos.Length; i++)
        {
            LaserTrap laser;
            if (i < lasers.Count) laser = lasers[i];
            else
            {
                GameObject go = new GameObject("Laser " + (i + 1));
                Undo.RegisterCreatedObjectUndo(go, "Laser");
                if (parent != null) go.transform.SetParent(parent, true);

                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(0.3f, 3f);

                GameObject beamGo = new GameObject("Beam");
                beamGo.transform.SetParent(go.transform, false);
                SpriteRenderer sr = beamGo.AddComponent<SpriteRenderer>();
                sr.sprite = beamSprite;
                sr.sortingOrder = 4;
                beamGo.transform.localScale = new Vector3(1.2f, 3f, 1f);

                laser = go.AddComponent<LaserTrap>();
                SerializedObject so = new SerializedObject(laser);
                so.FindProperty("beam").objectReferenceValue = sr;
                so.FindProperty("alarmSfx").objectReferenceValue = alarm;
                so.FindProperty("startOffset").floatValue = i * 0.7f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Move(laser, LaserPos[i]);
        }
    }

    // ---------------------------------------------------------------- yardımcılar

    static bool TouchesFloor(int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int nx = x + dx, ny = y + dy;
            if (ny < 0 || ny >= FloorRows.Length || nx < 0 || nx >= FloorRows[ny].Length) continue;
            if (FloorRows[ny][nx] != ' ') return true;
        }
        return false;
    }

    static Tilemap FindTilemap(string name) =>
        Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == name);

    static PickupType TypeOf(Pickup p) => (PickupType)new SerializedObject(p).FindProperty("type").enumValueIndex;

    static void Move(Component c, Vector2Int cell)
    {
        if (c == null) return;
        Undo.RecordObject(c.transform, "Move " + c.name);
        c.transform.position = World(cell);
    }

    static void SetInt(Object o, string field, int value)
    {
        SerializedObject so = new SerializedObject(o);
        so.FindProperty(field).intValue = value;
        so.ApplyModifiedProperties();
    }

    static Pickup Duplicate(Pickup source, string name)
    {
        GameObject copy = Object.Instantiate(source.gameObject, source.transform.parent);
        copy.name = name;
        Undo.RegisterCreatedObjectUndo(copy, "Duplicate " + name);
        return copy.GetComponent<Pickup>();
    }

    static Sprite CoinSprite()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefab/Coin.prefab");
        SpriteRenderer sr = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>() : null;
        return sr != null ? sr.sprite : null;
    }

    static TileBase LoadTile(string path) => AssetDatabase.LoadAssetAtPath<TileBase>(path);

    static TileBase MakeTile(string png, bool solid)
    {
        string path = GenDir + png + (solid ? "_solid" : "") + ".asset";
        Tile existing = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (existing != null) return existing;

        string src = System.IO.File.Exists("Assets/_Project/Art/PNG/Tiles/" + png + ".png")
            ? "Assets/_Project/Art/PNG/Tiles/" + png + ".png"
            : TileDir + png + ".png";

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Art/Tiles/Generated"))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Tiles", "Generated");

        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = LoadSprite(src, 64, FilterMode.Point);
        tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    static Sprite LoadSprite(string path, int ppu, FilterMode filter)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spritePixelsPerUnit != ppu))
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.filterMode = filter;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }
}
