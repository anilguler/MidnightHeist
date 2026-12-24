using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Editör aracı: seçili muhafıza (seçim yoksa Guard2'ye) silah verir.
/// Bullet prefab'ını oluşturur (yoksa), GuardGun bileşenini ve namlu noktasını ekler,
/// sprite'ı silahlı askerle değiştirir. Ateş etme kararı GuardBrain'de (Attack durumu).
/// </summary>
public static class HeistGunnerBuilder
{
    const string BulletPath = "Assets/_Project/Prefab/Bullet.prefab";

    [MenuItem("Heist/Make Gunner (select a Guard)")]
    static void MakeGunner()
    {
        GameObject guard = Selection.activeGameObject;
        if (guard == null || guard.GetComponent<GuardBrain>() == null) guard = GameObject.Find("Guard2");
        if (guard == null || guard.GetComponent<GuardBrain>() == null)
        {
            EditorUtility.DisplayDialog("Heist", "GuardBrain olan bir muhafız seç (ör. Guard2).", "Tamam");
            return;
        }

        Bullet bulletPrefab = EnsureBulletPrefab();

        Undo.SetCurrentGroupName("Make Gunner");
        int group = Undo.GetCurrentGroup();

        Transform visual = new SerializedObject(guard.GetComponent<GuardBrain>()).FindProperty("visual").objectReferenceValue as Transform;
        if (visual == null) visual = guard.transform.Find("Visual");

        // Namlu noktası Visual'ın çocuğu: muhafız döndükçe onunla döner
        Transform muzzle = visual.Find("FirePoint");
        if (muzzle == null)
        {
            GameObject go = new GameObject("FirePoint");
            Undo.RegisterCreatedObjectUndo(go, "FirePoint");
            go.transform.SetParent(visual, false);
            muzzle = go.transform;
        }
        muzzle.localPosition = new Vector3(0.55f, -0.12f, 0f);

        GuardGun gun = guard.GetComponent<GuardGun>();
        if (gun == null) gun = Undo.AddComponent<GuardGun>(guard);
        SerializedObject so = new SerializedObject(gun);
        so.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
        so.FindProperty("firePoint").objectReferenceValue = muzzle;
        so.FindProperty("shotSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Sfx/gunshot.wav");
        so.ApplyModifiedPropertiesWithoutUndo();

        // Silahlı asker görünümü
        Sprite gunSprite = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/PNG/Soldier 1/soldier1_gun.png").OfType<Sprite>().FirstOrDefault();
        SpriteRenderer sr = visual.GetComponentInChildren<SpriteRenderer>();
        if (sr != null && gunSprite != null)
        {
            Undo.RecordObject(sr, "Gun sprite");
            sr.sprite = gunSprite;
        }

        // GuardBrain'de "gun" alanı varsa bağla (öğrenci Attack durumunu yazınca)
        SerializedObject brain = new SerializedObject(guard.GetComponent<GuardBrain>());
        SerializedProperty gunField = brain.FindProperty("gun");
        if (gunField != null)
        {
            gunField.objectReferenceValue = gun;
            brain.ApplyModifiedPropertiesWithoutUndo();
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(guard.scene);
        Debug.Log("Heist: " + guard.name + " artık silahlı." + (gunField == null ? " GuardBrain'e 'gun' alanını ekleyince bu komutu tekrar çalıştır." : "") + " Sahneyi kaydet.");
    }

    static Bullet EnsureBulletPrefab()
    {
        Bullet existing = AssetDatabase.LoadAssetAtPath<Bullet>(BulletPath);
        if (existing != null) return existing;

        string spritePath = "Assets/_Project/Art/Generated/bullet.png";
        TextureImporter ti = AssetImporter.GetAtPath(spritePath) as TextureImporter;
        if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spritePixelsPerUnit != 64))
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 64;
            ti.SaveAndReimport();
        }
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(spritePath).OfType<Sprite>().FirstOrDefault();

        GameObject go = new GameObject("Bullet");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 6;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.08f;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        Bullet bullet = go.AddComponent<Bullet>();
        SerializedObject so = new SerializedObject(bullet);
        so.FindProperty("hitMask").intValue = (1 << LayerMask.NameToLayer("Player")) | (1 << LayerMask.NameToLayer("Wall"));
        so.ApplyModifiedPropertiesWithoutUndo();

        Light2D glow = go.AddComponent<Light2D>();
        glow.lightType = Light2D.LightType.Point;
        glow.color = new Color(1f, 0.85f, 0.4f);
        glow.intensity = 0.8f;
        glow.pointLightInnerRadius = 0.05f;
        glow.pointLightOuterRadius = 0.7f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, BulletPath);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Bullet>();
    }
}
