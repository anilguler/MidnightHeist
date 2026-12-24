using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Editör aracı: Pause, Game Over, Level Complete panellerini ve ana menüyü sahneye kurar.
/// Kullanım: ilgili sahneyi aç, üst menüden Heist > ... komutunu çalıştır, sahneyi kaydet.
/// Oyun koduna dahil değildir (Editor klasöründe), build'e girmez.
/// </summary>
public static class HeistUIBuilder
{
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    static Sprite Box => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    static Sprite Knob => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
    static Sprite Background => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");

    // ---------------------------------------------------------------- level sahnesi

    [MenuItem("Heist/Build Game UI (open Level scene)")]
    static void BuildLevelUI()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        GameStateManager manager = Object.FindFirstObjectByType<GameStateManager>();

        if (canvas == null || manager == null)
        {
            EditorUtility.DisplayDialog("Heist UI",
                "Sahnede Canvas ve GameStateManager (GameManager nesnesi) bulunamadı. Level01 sahnesini açtığından emin ol.",
                "Tamam");
            return;
        }

        EnsureEventSystem();

        foreach (string old in new[] { "PausePanel", "GameOverPanel", "LevelCompletePanel" })
        {
            Transform t = canvas.transform.Find(old);
            if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
        }

        // Pause
        GameObject pause = MakePanel(canvas.transform, "PausePanel", "PAUSED", Color.white);
        Button resume = MakeButton(pause.transform, "ResumeButton", "Resume", new Vector2(0, 110), manager.Resume);
        MakeButton(pause.transform, "RestartButton", "Restart", new Vector2(0, -20), manager.Restart);
        MakeButton(pause.transform, "MenuButton", "Main Menu", new Vector2(0, -150), manager.LoadMainMenu);
        MakeVolumeRow(pause.transform, new Vector2(0, -290));

        // Game Over
        GameObject over = MakePanel(canvas.transform, "GameOverPanel", "CAUGHT!", new Color(1f, 0.3f, 0.3f));
        Button retry = MakeButton(over.transform, "RestartButton", "Try Again", new Vector2(0, 80), manager.Restart);
        MakeButton(over.transform, "MenuButton", "Main Menu", new Vector2(0, -50), manager.LoadMainMenu);

        // Level Complete
        GameObject win = MakePanel(canvas.transform, "LevelCompletePanel", "HEIST COMPLETE!", new Color(0.4f, 1f, 0.5f));
        Button next = MakeButton(win.transform, "NextButton", "Next Level", new Vector2(0, 80), manager.NextLevel);
        MakeButton(win.transform, "MenuButton", "Main Menu", new Vector2(0, -50), manager.LoadMainMenu);

        GameUI ui = canvas.GetComponent<GameUI>();
        if (ui == null) ui = Undo.AddComponent<GameUI>(canvas.gameObject);

        SetRef(ui, "pausePanel", pause);
        SetRef(ui, "gameOverPanel", over);
        SetRef(ui, "levelCompletePanel", win);
        SetRef(ui, "pauseFirst", resume);
        SetRef(ui, "gameOverFirst", retry);
        SetRef(ui, "levelCompleteFirst", next);

        pause.SetActive(false);
        over.SetActive(false);
        win.SetActive(false);

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Debug.Log("Heist UI: Pause, Game Over ve Level Complete panelleri kuruldu. Sahneyi kaydetmeyi unutma (Cmd+S).");
    }

    // ---------------------------------------------------------------- ana menü sahnesi

    [MenuItem("Heist/Build Main Menu UI (open MainMenu scene)")]
    static void BuildMainMenuUI()
    {
        EnsureEventSystem();

        GameObject old = GameObject.Find("MenuCanvas");
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject canvasGo = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Create MenuCanvas");

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        RectTransform bg = NewRect("Background", canvasGo.transform);
        Stretch(bg);
        Image bgImage = bg.gameObject.AddComponent<Image>();
        bgImage.color = new Color(0.05f, 0.07f, 0.13f, 1f);
        bgImage.raycastTarget = false;

        MakeText(canvasGo.transform, "Title", "MIDNIGHT HEIST", 130, new Vector2(0, 300), new Vector2(1600, 180), new Color(1f, 0.85f, 0.3f));
        MakeText(canvasGo.transform, "Subtitle", "Sneak in. Grab the loot. Do not get caught.", 40, new Vector2(0, 190), new Vector2(1400, 70), new Color(0.8f, 0.85f, 0.95f));

        GameObject controller = new GameObject("MenuController");
        Undo.RegisterCreatedObjectUndo(controller, "Create MenuController");
        MainMenu menu = controller.AddComponent<MainMenu>();

        Button play = MakeButton(canvasGo.transform, "PlayButton", "Play", new Vector2(0, 40), menu.Play);
        MakeButton(canvasGo.transform, "QuitButton", "Quit", new Vector2(0, -90), menu.Quit);
        MakeVolumeRow(canvasGo.transform, new Vector2(0, -240));

        MakeText(canvasGo.transform, "Controls", "WASD move   Shift run   Ctrl sneak   Click / Space throw coin   Esc pause", 32, new Vector2(0, -430), new Vector2(1700, 60), new Color(0.6f, 0.65f, 0.75f));

        SetRef(menu, "firstSelected", play);

        EditorSceneManager.MarkSceneDirty(canvasGo.scene);
        Debug.Log("Heist UI: Ana menü kuruldu. Sahneyi kaydetmeyi unutma (Cmd+S).");
    }

    // ---------------------------------------------------------------- yardımcılar

    static void EnsureEventSystem()
    {
        EventSystem es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            es = go.GetComponent<EventSystem>();
        }

        StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
        if (legacy != null) Object.DestroyImmediate(legacy);

        if (es.GetComponent<InputSystemUIInputModule>() == null)
        {
            InputSystemUIInputModule module = es.gameObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform r, Vector2 position, Vector2 size)
    {
        r.anchorMin = Center;
        r.anchorMax = Center;
        r.pivot = Center;
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, Vector2 position, Vector2 dimensions, Color color)
    {
        RectTransform r = NewRect(name, parent);
        Place(r, position, dimensions);

        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    static GameObject MakePanel(Transform parent, string name, string title, Color titleColor)
    {
        RectTransform r = NewRect(name, parent);
        Stretch(r);

        Image img = r.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.8f);

        MakeText(r, "Title", title, 110, new Vector2(0, 280), new Vector2(1500, 160), titleColor);
        return r.gameObject;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 position, UnityAction onClick)
    {
        RectTransform r = NewRect(name, parent);
        Place(r, position, new Vector2(520, 100));

        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = Box;
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = img;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.17f, 0.22f, 0.33f, 1f);
        colors.highlightedColor = new Color(0.3f, 0.4f, 0.6f, 1f);
        colors.pressedColor = new Color(0.12f, 0.16f, 0.25f, 1f);
        colors.selectedColor = new Color(0.95f, 0.75f, 0.2f, 1f);
        button.colors = colors;

        TextMeshProUGUI text = MakeText(r, "Label", label, 48, Vector2.zero, Vector2.zero, Color.white);
        Stretch(text.rectTransform);

        if (onClick != null) UnityEventTools.AddPersistentListener(button.onClick, onClick);
        return button;
    }

    static void MakeVolumeRow(Transform parent, Vector2 position)
    {
        MakeText(parent, "VolumeLabel", "Volume", 36, position + new Vector2(0, 40), new Vector2(400, 50), Color.white);

        DefaultControls.Resources resources = new DefaultControls.Resources
        {
            standard = Box,
            background = Background,
            knob = Knob
        };

        GameObject sliderGo = DefaultControls.CreateSlider(resources);
        Undo.RegisterCreatedObjectUndo(sliderGo, "Create VolumeSlider");
        sliderGo.name = "VolumeSlider";
        sliderGo.transform.SetParent(parent, false);
        Place((RectTransform)sliderGo.transform, position + new Vector2(0, -20), new Vector2(520, 40));

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.8f;

        VolumeSettings volume = sliderGo.AddComponent<VolumeSettings>();
        SetRef(volume, "slider", slider);
    }

    static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- build settings

    [MenuItem("Heist/Add Scenes To Build Settings")]
    internal static void AddScenesToBuild()
    {
        string[] names = { "MainMenu", "Level01", "Level02" };
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();

        foreach (string n in names)
        {
            string path = "Assets/_Project/Scenes/" + n + ".unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                list.Add(new EditorBuildSettingsScene(path, true));
        }

        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();

        string summary = "";
        for (int i = 0; i < list.Count; i++) summary += i + ": " + list[i].path + "\n";
        Debug.Log("Heist: Build Settings guncellendi:\n" + summary);
    }

    // ---------------------------------------------------------------- ses kurulumu

    const string SfxDir = "Assets/_Project/Audio/Sfx/";
    const string MusicDir = "Assets/_Project/Audio/Music/";

    static AudioClip Sfx(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + n + ".wav");
    static AudioClip Music(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(MusicDir + n + ".wav");

    [MenuItem("Heist/Setup Audio (open scene)")]
    internal static void SetupAudio()
    {
        bool isMenu = Object.FindFirstObjectByType<MainMenu>() != null;

        // AudioManager: müzik + 2D efekt kaynağı
        AudioManager am = Object.FindFirstObjectByType<AudioManager>();
        if (am == null)
        {
            GameObject go = new GameObject("AudioManager");
            Undo.RegisterCreatedObjectUndo(go, "Create AudioManager");
            am = go.AddComponent<AudioManager>();
        }
        AudioSource[] sources = am.GetComponents<AudioSource>();
        AudioSource music = sources.Length > 0 ? sources[0] : am.gameObject.AddComponent<AudioSource>();
        AudioSource sfx = sources.Length > 1 ? sources[1] : am.gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false; music.spatialBlend = 0f; music.loop = true;
        sfx.playOnAwake = false; sfx.spatialBlend = 0f;

        SetRef(am, "musicSource", music);
        SetRef(am, "sfxSource", sfx);
        SetRef(am, "musicClip", Music(isMenu ? "music_menu" : "music_level"));
        SetRef(am, "caughtSfx", Sfx("caught"));
        SetRef(am, "levelCompleteSfx", Sfx("level_complete"));

        int count = 0;
        if (!isMenu)
        {
            PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();
            if (player != null)
            {
                PlayerFootsteps steps = player.GetComponent<PlayerFootsteps>();
                if (steps == null) steps = Undo.AddComponent<PlayerFootsteps>(player.gameObject);
                SetArray(steps, "stepClips", new Object[] { Sfx("step_1"), Sfx("step_2"), Sfx("step_3"), Sfx("step_4") });

                PlayerHealth health = player.GetComponent<PlayerHealth>();
                if (health != null) SetRef(health, "hitSfx", Sfx("hit"));
                CoinThrower thrower = player.GetComponent<CoinThrower>();
                if (thrower != null) SetRef(thrower, "throwSfx", Sfx("coin_throw"));
                count++;
            }

            foreach (Pickup p in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            {
                SerializedObject so = new SerializedObject(p);
                bool keycard = so.FindProperty("type").enumValueIndex == (int)PickupType.Keycard;
                SetRef(p, "pickupSfx", Sfx(keycard ? "pickup_keycard" : "pickup_loot"));
                count++;
            }

            foreach (Door d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
            {
                SetRef(d, "openSfx", Sfx("door_open"));
                SetRef(d, "lockedSfx", Sfx("door_locked"));
                count++;
            }

            foreach (LaserTrap l in Object.FindObjectsByType<LaserTrap>(FindObjectsSortMode.None))
            {
                SetRef(l, "alarmSfx", Sfx("laser_alarm"));
                count++;
            }

            foreach (GuardVision v in Object.FindObjectsByType<GuardVision>(FindObjectsSortMode.None))
            {
                GuardAudio ga = v.GetComponent<GuardAudio>();
                if (ga == null) ga = Undo.AddComponent<GuardAudio>(v.gameObject);
                SetRef(ga, "stepsLoop", Sfx("guard_steps_loop"));
                SetRef(ga, "alertClip", Sfx("guard_alert"));
                SetRef(ga, "vision", v);
                count++;
            }

            // Coin prefab'ı (sahnede değil, asset olarak)
            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefab/Coin.prefab");
            if (coinPrefab != null && coinPrefab.GetComponent<Coin>() != null)
            {
                SetRef(coinPrefab.GetComponent<Coin>(), "landSfx", Sfx("coin_land"));
                EditorUtility.SetDirty(coinPrefab);
                AssetDatabase.SaveAssets();
                count++;
            }
        }

        EditorSceneManager.MarkSceneDirty(am.gameObject.scene);
        Debug.Log("Heist: Ses kuruldu (" + (isMenu ? "menu muzigi" : "level muzigi + " + count + " nesne") + "). Sahneyi kaydet (Cmd+S).");
    }

    static void SetArray(Object target, string field, Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
