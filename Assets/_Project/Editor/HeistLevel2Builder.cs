using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Editör aracı: Level01'in kopyasından Level02'yi oluşturur ve onu daha büyük, daha zor bir haritaya çevirir.
/// 9 bölge, 5 muhafız (2'si silahlı) + uyuyan bekçi, 6 zamanlı lazerden oluşan bir lazer alanı,
/// alt koridorda hem yanıp sönen hem gezen bir lazer. Level01'in "Next Level" hedefi Level02 yapılır.
/// Sonra silah, ışık ve ses kurulumlarını Level02 için tekrar çalıştırır ve sahneyi kaydeder.
/// Kullanım: Level01'i aç → Heist > Create Level 2 (from open Level01).
/// </summary>
public static class HeistLevel2Builder
{
    // Zemin:  . taş  w ahşap  b depo  c koridor/lazer alanı  l açık ahşap (sunucu)  o kasa
    static readonly string[] FloorRows =
    {
        "                                                  ",
        " wwwwwwwwwwwwww .................. wwwwwwwwwwwwww ",
        " wwwwwwwwwwwwww .................. wwwwwwwwwwwwww ",
        " wwwwwwwwwwwwww .................. wwwwwwwwwwwwww ",
        " wwwwwwwwwwwwwww.................. wwwwwwwwwwwwww ",
        " wwwwwwwwwwwwwww.................. wwwwwwwwwwwwww ",
        " wwwwwwwwwwwwww ...................wwwwwwwwwwwwww ",
        " wwwwwwwwwwwwww ...................wwwwwwwwwwwwww ",
        " wwwwwwwwwwwwww .................. wwwwwwwwwwwwww ",
        " wwwwwwwwwwwwww .................. wwwwwwwwwwwwww ",
        "     bb                 cc                ll      ",
        " bbbbbbbbbb cccccccccccccccccccccccccc llllllllll ",
        " bbbbbbbbbb cccccccccccccccccccccccccc llllllllll ",
        " bbbbbbbbbb cccccccccccccccccccccccccc llllllllll ",
        " bbbbbbbbbb cccccccccccccccccccccccccclllllllllll ",
        " bbbbbbbbbbbcccccccccccccccccccccccccclllllllllll ",
        " bbbbbbbbbbbcccccccccccccccccccccccccc llllllllll ",
        " bbbbbbbbbb cccccccccccccccccccccccccc llllllllll ",
        " bbbbbbbbbb cccccccccccccccccccccccccc llllllllll ",
        " bbbbbbbbbb cccccccccccccccccccccccccc llllllllll ",
        "     bb             cc                            ",
        " bbbbbbbbbbbbbb     cc             oooooooooooooo ",
        " bbbbbbbbbbbbbb     cc             oooooooooooooo ",
        " bbbbbbbbbbbbbb .................. oooooooooooooo ",
        " bbbbbbbbbbbbbb .................. oooooooooooooo ",
        " bbbbbbbbbbbbbb...................ooooooooooooooo ",
        " bbbbbbbbbbbbbb................... oooooooooooooo ",
        " bbbbbbbbbbbbbb .................. oooooooooooooo ",
        " bbbbbbbbbbbbbb .................. oooooooooooooo ",
        " bbbbbbbbbbbbbb                    oooooooooooooo ",
        " bbbbbbbbbbbbbb                    oooooooooooooo ",
        "                                                  "
    };

    // Engeller: # sütun  x sandık/raf  p bitki. Dış duvarlar otomatik.
    static readonly string[] CoverRows =
    {
        "                                                  ",
        "                p                p                ",
        "                                                  ",
        "                   ##    ##             x         ",
        "      x  x         ##    ##             x         ",
        "                                                  ",
        "      x  x                                  xx    ",
        "                   ##    ##                       ",
        "                   ##    ##                       ",
        "                p                                 ",
        "                                                  ",
        "                                                  ",
        "    x                                    x  x     ",
        "    x                                    x  x     ",
        "    x  x                                    x     ",
        "       x                                          ",
        "       x                                          ",
        "   xx                                    x  x     ",
        "                                         x  x     ",
        "                                                  ",
        "                                                  ",
        "                                                  ",
        "                                                  ",
        "    xx            x                               ",
        "         x                             #    #     ",
        "         x                                        ",
        "                                                  ",
        "   x       xx                          #    #     ",
        "                           x                      ",
        "       x                                          ",
        "                                                  ",
        "                                                  "
    };

    const int OffsetX = -4, OffsetY = 4;
    static Vector3Int Cell(int x, int y) => new Vector3Int(x + OffsetX, OffsetY - y, 0);
    static Vector3 World(Vector2 p) => new Vector3(p.x + OffsetX + 0.5f, OffsetY - p.y + 0.5f, 0f);

    static readonly Vector2 PlayerStart = new Vector2(3f, 29f);
    static readonly Vector2 KeycardPos = new Vector2(47f, 2f);
    static readonly Vector2 DoorPos = new Vector2(34f, 25f);
    static readonly Vector2 ExitPos = new Vector2(47f, 29f);
    static readonly Vector2 SleeperPos = new Vector2(47f, 16f);
    static readonly Vector2 CratePos = new Vector2(2f, 12f);
    static readonly Vector2 SilencerPos = new Vector2(1f, 1f);
    static readonly Vector2[] CoinPos = { new Vector2(13f, 22f), new Vector2(12f, 30f), new Vector2(9f, 18f), new Vector2(13f, 1f) };
    static readonly (Vector2 pos, int value)[] LootPos = { (new Vector2(13f, 8f), 100), (new Vector2(9f, 12f), 100), (new Vector2(17f, 9f), 150), (new Vector2(47f, 11f), 200), (new Vector2(47f, 19f), 200), (new Vector2(37f, 22f), 300), (new Vector2(42f, 29f), 300), (new Vector2(47f, 22f), 300), (new Vector2(41f, 25f), 300) };

    // (silahlı mı, devriye noktaları)
    static readonly (bool gunner, Vector2[] route)[] Guards =
    {
        (false, new[] { new Vector2(17f, 2f), new Vector2(23f, 2f), new Vector2(23f, 6f), new Vector2(17f, 6f) }),
        (true, new[] { new Vector2(28f, 2f), new Vector2(32f, 2f), new Vector2(32f, 9f), new Vector2(28f, 9f) }),
        (false, new[] { new Vector2(37f, 7f), new Vector2(47f, 7f), new Vector2(47f, 4f), new Vector2(42f, 4f) }),
        (true, new[] { new Vector2(17f, 25f), new Vector2(32f, 25f) }),
        (false, new[] { new Vector2(3f, 2f), new Vector2(12f, 2f), new Vector2(12f, 8f), new Vector2(3f, 8f) }),
    };

    struct LaserSpec
    {
        public Vector2 pos; public float length; public bool horizontal, alwaysOn;
        public float on, off, offset; public Vector3 move; public float moveSpeed;
        public LaserSpec(Vector2 pos, float length, bool horizontal, bool alwaysOn, float on, float off, float offset, Vector3 move, float moveSpeed)
        {
            this.pos = pos; this.length = length; this.horizontal = horizontal; this.alwaysOn = alwaysOn;
            this.on = on; this.off = off; this.offset = offset; this.move = move; this.moveSpeed = moveSpeed;
        }
    }

    // (konum, uzunluk, yatay, sürekli açık, açık süre, kapalı süre, gecikme, hareket(dx, dy, mesafe), hız)
    static readonly LaserSpec[] Lasers =
    {
        new LaserSpec(new Vector2(15f, 15f), 9f, false, false, 2.0f, 1.4f, 0.0f, Vector3.zero, 0f),
        new LaserSpec(new Vector2(19f, 15f), 9f, false, false, 2.0f, 1.4f, 0.55f, Vector3.zero, 0f),
        new LaserSpec(new Vector2(23f, 15f), 9f, false, false, 2.0f, 1.4f, 1.1f, Vector3.zero, 0f),
        new LaserSpec(new Vector2(27f, 15f), 9f, false, false, 2.0f, 1.4f, 1.65f, Vector3.zero, 0f),
        new LaserSpec(new Vector2(31f, 15f), 9f, false, false, 2.0f, 1.4f, 2.2f, Vector3.zero, 0f),
        new LaserSpec(new Vector2(35f, 15f), 9f, false, false, 2.0f, 1.4f, 2.75f, Vector3.zero, 0f),
        new LaserSpec(new Vector2(24f, 25.5f), 6f, false, false, 2.4f, 1.2f, 0.3f, new Vector3(1f, 0f, 5f), 1.6f),
        new LaserSpec(new Vector2(5.5f, 20f), 2f, true, false, 1.5f, 1.5f, 0.0f, Vector3.zero, 0f),
    };

    const string L1 = "Assets/_Project/Scenes/Level01.unity";
    const string L2 = "Assets/_Project/Scenes/Level02.unity";

    [MenuItem("Heist/Create Level 2 (from open Level01)")]
    static void Create()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.path != L1)
        {
            EditorUtility.DisplayDialog("Heist", "Önce Level01 sahnesini aç.", "Tamam");
            return;
        }
        bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(L2) != null;
        if (!EditorUtility.DisplayDialog("Heist",
                "Level01 kaydedilip kopyalanacak ve Level02 oluşturulacak" + (exists ? " (mevcut Level02 SİLİNİP yeniden oluşturulur)" : "") + ". Devam?",
                "Oluştur", "Vazgeç"))
            return;

        // Level01 bitince Level02'ye geçilsin
        SetNextLevel("Level02");
        EditorSceneManager.SaveScene(active);

        if (exists) AssetDatabase.DeleteAsset(L2);
        AssetDatabase.CopyAsset(L1, L2);
        Scene level2 = EditorSceneManager.OpenScene(L2);

        SetNextLevel("");   // Level02 son level: bitince ana menü
        BuildTiles();
        PlaceObjects();
        BuildGuards();
        BuildLasers();

        // Silah, ışık ve ses kurulumlarını yeni nesneler için tekrar çalıştır
        HeistUIBuilder.SetupAudio();      // önce ses (pickup seslerini atar)
        HeistWeaponBuilder.Setup();       // sonra silahlar (susturucuya kendi sesini verir)
        HeistLightBuilder.Setup();        // en son ışıklar (yeni lazer ve muhafızlar dahil)
        HeistUIBuilder.AddScenesToBuild();

        EditorSceneManager.MarkSceneDirty(level2);
        EditorSceneManager.SaveScene(level2);
        Debug.Log("Heist: Level02 oluşturuldu ve kaydedildi. Level01'in Next Level hedefi: Level02.");
    }

    // ---------------------------------------------------------------- harita

    static void BuildTiles()
    {
        Tilemap floor = FindTilemap("Floor"), walls = FindTilemap("Walls"), decor = FindTilemap("Decor");
        floor.ClearAllTiles();
        walls.ClearAllTiles();
        if (decor != null)
        {
            decor.ClearAllTiles();
            Transform lamp = decor.transform.Find("HutLamp");
            if (lamp != null) Object.DestroyImmediate(lamp.gameObject);
        }

        var floorTiles = new Dictionary<char, TileBase>
        {
            { '.', Tile("Assets/_Project/Art/Tiles/tile_07_0.asset") },
            { 'w', Tile("Assets/_Project/Art/Tiles/Generated/tile_42.asset") },
            { 'b', Tile("Assets/_Project/Art/Tiles/Generated/tile_349.asset") },
            { 'c', Tile("Assets/_Project/Art/Tiles/Generated/tile_10.asset") },
            { 'l', Tile("Assets/_Project/Art/Tiles/Generated/tile_96.asset") },
            { 'o', Tile("Assets/_Project/Art/Tiles/Generated/tile_13.asset") },
        };
        TileBase wall = Tile("Assets/_Project/Art/Tiles/tile_86_0.asset");
        var coverTiles = new Dictionary<char, TileBase>
        {
            { '#', wall },
            { 'x', Tile("Assets/_Project/Art/Tiles/Generated/tile_129_solid.asset") },
            { 'p', Tile("Assets/_Project/Art/Tiles/Generated/tile_183_solid.asset") },
        };

        for (int y = 0; y < FloorRows.Length; y++)
        for (int x = 0; x < FloorRows[y].Length; x++)
        {
            char f = FloorRows[y][x], c = CoverRows[y][x];
            if (f != ' ') floor.SetTile(Cell(x, y), floorTiles[f]);
            if (c != ' ') walls.SetTile(Cell(x, y), coverTiles[c]);
            else if (f == ' ' && TouchesFloor(x, y)) walls.SetTile(Cell(x, y), wall);
        }
        floor.CompressBounds();
        walls.CompressBounds();
    }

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

    // ---------------------------------------------------------------- nesneler

    static void PlaceObjects()
    {
        Move(Object.FindFirstObjectByType<PlayerMovement>(), PlayerStart);
        Move(Object.FindFirstObjectByType<Door>(), DoorPos);
        Move(Object.FindFirstObjectByType<ExitZone>(), ExitPos);

        WeaponCrate crate = Object.FindFirstObjectByType<WeaponCrate>();
        Move(crate, CratePos);

        SleeperBrain sleeper = Object.FindFirstObjectByType<SleeperBrain>();
        Move(sleeper, SleeperPos);
        GameObject spot = GameObject.Find("SleeperSpot");
        if (spot != null) spot.transform.position = World(SleeperPos);

        List<Pickup> pickups = Object.FindObjectsByType<Pickup>(FindObjectsSortMode.InstanceID).ToList();
        Move(pickups.FirstOrDefault(p => TypeOf(p) == PickupType.Keycard), KeycardPos);
        Move(pickups.FirstOrDefault(p => TypeOf(p) == PickupType.Silencer), SilencerPos);

        List<Pickup> loot = pickups.Where(p => TypeOf(p) == PickupType.Loot).ToList();
        Resize(loot, LootPos.Length, "Loot");
        for (int i = 0; i < loot.Count; i++)
        {
            Move(loot[i], LootPos[i].pos);
            SerializedObject so = new SerializedObject(loot[i]);
            so.FindProperty("value").intValue = LootPos[i].value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        List<Pickup> coins = pickups.Where(p => TypeOf(p) == PickupType.Coin).ToList();
        Resize(coins, CoinPos.Length, "CoinPickup");
        for (int i = 0; i < coins.Count; i++) Move(coins[i], CoinPos[i]);

        if (Camera.main != null)
        {
            Vector3 p = World(PlayerStart);
            Camera.main.transform.position = new Vector3(p.x, p.y, Camera.main.transform.position.z);
        }
    }

    static void Resize(List<Pickup> list, int count, string baseName)
    {
        if (list.Count == 0) return;
        while (list.Count < count)
        {
            GameObject copy = Object.Instantiate(list[0].gameObject, list[0].transform.parent);
            copy.name = baseName + " (" + list.Count + ")";
            list.Add(copy.GetComponent<Pickup>());
        }
        while (list.Count > count)
        {
            Object.DestroyImmediate(list[list.Count - 1].gameObject);
            list.RemoveAt(list.Count - 1);
        }
    }

    // ---------------------------------------------------------------- muhafızlar

    static void BuildGuards()
    {
        List<GuardBrain> all = Object.FindObjectsByType<GuardBrain>(FindObjectsSortMode.InstanceID).ToList();
        GuardBrain meleeTemplate = all.FirstOrDefault(g => g.GetComponent<GuardGun>() == null);
        GuardBrain gunnerTemplate = all.FirstOrDefault(g => g.GetComponent<GuardGun>() != null) ?? meleeTemplate;
        if (meleeTemplate == null) return;

        // Eski devriye rotalarını sil, yenileri bir kökün altında topla
        foreach (string old in new[] { "PatrolRoute", "PatrolRoute2" })
        {
            GameObject go = GameObject.Find(old);
            if (go != null) Object.DestroyImmediate(go);
        }
        GameObject routesRoot = GameObject.Find("PatrolRoutes") ?? new GameObject("PatrolRoutes");

        var unusedMelee = all.Where(g => g.GetComponent<GuardGun>() == null).ToList();
        var unusedGunner = all.Where(g => g.GetComponent<GuardGun>() != null).ToList();

        for (int i = 0; i < Guards.Length; i++)
        {
            bool gunner = Guards[i].gunner;
            List<GuardBrain> pool = gunner ? unusedGunner : unusedMelee;
            GuardBrain guard;
            if (pool.Count > 0) { guard = pool[0]; pool.RemoveAt(0); }
            else
            {
                GuardBrain template = gunner ? gunnerTemplate : meleeTemplate;
                guard = Object.Instantiate(template.gameObject, template.transform.parent).GetComponent<GuardBrain>();
            }
            guard.gameObject.name = "Guard" + (i + 1) + (gunner ? " (gunner)" : "");

            // Rota
            Transform route = new GameObject("Route_" + guard.gameObject.name).transform;
            route.SetParent(routesRoot.transform, false);
            Vector2[] wps = Guards[i].route;
            Transform[] points = new Transform[wps.Length];
            for (int w = 0; w < wps.Length; w++)
            {
                points[w] = new GameObject("WP" + (w + 1)).transform;
                points[w].SetParent(route, false);
                points[w].position = World(wps[w]);
            }

            GuardPatrol patrol = guard.GetComponent<GuardPatrol>();
            SerializedObject so = new SerializedObject(patrol);
            SerializedProperty arr = so.FindProperty("waypoints");
            arr.arraySize = points.Length;
            for (int w = 0; w < points.Length; w++) arr.GetArrayElementAtIndex(w).objectReferenceValue = points[w];
            so.ApplyModifiedPropertiesWithoutUndo();

            guard.transform.position = World(wps[0]);
        }

        // Fazla kalan muhafızlar
        foreach (GuardBrain extra in unusedMelee.Concat(unusedGunner)) Object.DestroyImmediate(extra.gameObject);
    }

    // ---------------------------------------------------------------- lazerler

    static void BuildLasers()
    {
        List<LaserTrap> lasers = Object.FindObjectsByType<LaserTrap>(FindObjectsSortMode.InstanceID).ToList();
        if (lasers.Count == 0) return;

        while (lasers.Count < Lasers.Length)
        {
            GameObject copy = Object.Instantiate(lasers[0].gameObject, lasers[0].transform.parent);
            copy.name = "Laser " + (lasers.Count + 1);
            lasers.Add(copy.GetComponent<LaserTrap>());
        }
        while (lasers.Count > Lasers.Length)
        {
            Object.DestroyImmediate(lasers[lasers.Count - 1].gameObject);
            lasers.RemoveAt(lasers.Count - 1);
        }

        for (int i = 0; i < Lasers.Length; i++)
        {
            LaserSpec s = Lasers[i];
            LaserTrap laser = lasers[i];
            Transform t = laser.transform;
            t.position = World(s.pos);
            t.rotation = Quaternion.Euler(0f, 0f, s.horizontal ? 90f : 0f);

            BoxCollider2D box = laser.GetComponent<BoxCollider2D>();
            if (box != null) box.size = new Vector2(0.3f, s.length);
            Transform beam = t.Find("Beam");
            if (beam != null) beam.localScale = new Vector3(1.2f, s.length, 1f);

            SerializedObject so = new SerializedObject(laser);
            so.FindProperty("alwaysOn").boolValue = s.alwaysOn;
            so.FindProperty("onTime").floatValue = s.on;
            so.FindProperty("offTime").floatValue = s.off;
            so.FindProperty("startOffset").floatValue = s.offset;
            so.ApplyModifiedPropertiesWithoutUndo();

            LaserMover mover = laser.GetComponent<LaserMover>();
            if (s.moveSpeed > 0f)
            {
                if (mover == null) mover = laser.gameObject.AddComponent<LaserMover>();
                SerializedObject m = new SerializedObject(mover);
                m.FindProperty("direction").vector2Value = new Vector2(s.move.x, s.move.y);
                m.FindProperty("distance").floatValue = s.move.z;
                m.FindProperty("speed").floatValue = s.moveSpeed;
                m.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (mover != null) Object.DestroyImmediate(mover);
        }
    }

    // ---------------------------------------------------------------- yardımcılar

    static void SetNextLevel(string sceneName)
    {
        GameStateManager gm = Object.FindFirstObjectByType<GameStateManager>();
        if (gm == null) return;
        SerializedObject so = new SerializedObject(gm);
        so.FindProperty("nextLevelScene").stringValue = sceneName;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
    }

    static Tilemap FindTilemap(string name) =>
        Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == name);

    static TileBase Tile(string path) => AssetDatabase.LoadAssetAtPath<TileBase>(path);

    static PickupType TypeOf(Pickup p) => (PickupType)new SerializedObject(p).FindProperty("type").enumValueIndex;

    static void Move(Component c, Vector2 cell)
    {
        if (c != null) c.transform.position = World(cell);
    }
}
