using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// Editör aracı: uyuyan bekçinin odasına küçük bir nöbet kulübesi kurar.
/// 3×3 ahşap zeminli iç alan, etrafında duvar, batıda kapı boşluğu; içinde yatak, masa, sandalye ve lamba.
/// Yatak/sandalye "Decor" tilemap'ine (çarpışmasız), masa Walls'a (katı) boyanır.
/// Sadece kulübenin hücrelerini değiştirir, haritanın geri kalanına dokunmaz.
/// </summary>
public static class HeistHutBuilder
{
    const int OffsetX = -4, OffsetY = 4;          // HeistLevelBuilder ile aynı ızgara
    static Vector3Int Cell(int x, int y) => new Vector3Int(x + OffsetX, OffsetY - y, 0);
    static Vector3 World(int x, int y) => new Vector3(x + OffsetX + 0.5f, OffsetY - y + 0.5f, 0f);

    // Kulübe: iç alan x 34..36, y 12..13; duvar halkası x 33..37, y 11..14; kapı (33,13). Odanın içinde serbest durur.
    const int X0 = 33, X1 = 37, Y0 = 11, Y1 = 14;
    static readonly Vector2Int DoorCell = new Vector2Int(33, 13);

    [MenuItem("Heist/Build Sleeper Hut (open Level01)")]
    static void Build()
    {
        Tilemap floor = FindTilemap("Floor");
        Tilemap walls = FindTilemap("Walls");
        if (floor == null || walls == null)
        {
            EditorUtility.DisplayDialog("Heist", "Floor/Walls bulunamadı. Level01'i aç.", "Tamam");
            return;
        }

        Undo.SetCurrentGroupName("Build Sleeper Hut");
        int group = Undo.GetCurrentGroup();

        Tilemap decor = FindTilemap("Decor");
        if (decor == null)
        {
            GameObject go = new GameObject("Decor", typeof(Tilemap), typeof(TilemapRenderer));
            Undo.RegisterCreatedObjectUndo(go, "Decor");
            go.transform.SetParent(floor.transform.parent, false);
            decor = go.GetComponent<Tilemap>();
            go.GetComponent<TilemapRenderer>().sortingOrder = 2;   // zeminin ve duvarın üstünde, karakterlerin altında
        }

        Undo.RegisterCompleteObjectUndo(new Object[] { floor, walls, decor }, "Build Sleeper Hut");

        TileBase wall = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/_Project/Art/Tiles/tile_86_0.asset");
        TileBase hutFloor = Tile("tile_42", false);
        TileBase roomFloor = Tile("tile_96", false);

        // Duvar halkası + iç zemin
        for (int y = Y0; y <= Y1; y++)
        for (int x = X0; x <= X1; x++)
        {
            bool ring = x == X0 || x == X1 || y == Y0 || y == Y1;
            Vector3Int c = Cell(x, y);
            if (ring && new Vector2Int(x, y) != DoorCell)
            {
                floor.SetTile(c, roomFloor);
                walls.SetTile(c, wall);
            }
            else
            {
                floor.SetTile(c, ring ? roomFloor : hutFloor);
                walls.SetTile(c, null);
            }
        }

        // Eşya: yatak (2 hücre), sandalye çarpışmasız; masa katı
        decor.SetTile(Cell(35, 13), Tile("tile_430", false));
        decor.SetTile(Cell(36, 13), Tile("tile_431", false));
        decor.SetTile(Cell(34, 12), Tile("tile_478", false));
        walls.SetTile(Cell(35, 12), Tile("tile_456", true));

        // Bekçi yatağın üstünde uyusun
        SleeperBrain sleeper = Object.FindFirstObjectByType<SleeperBrain>();
        if (sleeper != null)
        {
            Undo.RecordObject(sleeper.transform, "Move Sleeper");
            sleeper.transform.position = World(35, 13);
        }
        GameObject spot = GameObject.Find("SleeperSpot");
        if (spot != null) { Undo.RecordObject(spot.transform, "Spot"); spot.transform.position = World(35, 13); }

        // Masada küçük sıcak lamba
        Transform lamp = decor.transform.Find("HutLamp");
        if (lamp == null)
        {
            GameObject go = new GameObject("HutLamp");
            Undo.RegisterCreatedObjectUndo(go, "HutLamp");
            go.transform.SetParent(decor.transform, false);
            lamp = go.transform;
        }
        lamp.position = World(36, 12);
        Light2D light = lamp.GetComponent<Light2D>();
        if (light == null) light = Undo.AddComponent<Light2D>(lamp.gameObject);
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(1f, 0.75f, 0.4f);
        light.intensity = 0.9f;
        light.pointLightInnerRadius = 0.4f;
        light.pointLightOuterRadius = 2.6f;
        light.pointLightInnerAngle = 360f;
        light.pointLightOuterAngle = 360f;
        light.falloffIntensity = 0.6f;
        light.shadowsEnabled = true;

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(floor.gameObject.scene);
        Debug.Log("Heist: Bekçi kulübesi kuruldu. Sahneyi kaydet (Cmd+S).");
    }

    static Tilemap FindTilemap(string name) =>
        Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == name);

    static TileBase Tile(string png, bool solid)
    {
        string dir = "Assets/_Project/Art/Tiles/Generated";
        string path = dir + "/" + png + (solid ? "_solid" : "") + ".asset";
        Tile existing = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Project/Art/Tiles", "Generated");
        string src = "Assets/_Project/Art/PNG/Tiles/" + png + ".png";
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = AssetDatabase.LoadAllAssetsAtPath(src).OfType<Sprite>().FirstOrDefault();
        tile.colliderType = solid ? UnityEngine.Tilemaps.Tile.ColliderType.Grid : UnityEngine.Tilemaps.Tile.ColliderType.None;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }
}
