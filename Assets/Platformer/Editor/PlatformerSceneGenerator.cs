using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class PlatformerSceneGenerator
{
    private const string RootPath = "Assets/Platformer";
    private const string MainMenuPath = RootPath + "/Scenes/MainMenu.unity";
    private const string LevelPath = RootPath + "/Scenes/Level1.unity";
    private const string SpriteAssetPath = RootPath + "/Art/PlatformerSprites.asset";
    private const string PlayerSpritePath = RootPath + "/Art/Resources/PlayerSprites/GamerPlayerIdle.png";
    private const string MusicAssetPath = "Assets/SourceFiles/SoundFX/Music_Ethereal.ogg";
    private const string CreateScenesMenuPath = "Tools/Plataformas 2D/Crear escenas del juego";

    private static Sprite pixelSprite;
    private static Sprite spikeSprite;
    private static Sprite playerIdleSprite;

    static PlatformerSceneGenerator()
    {
        EditorApplication.delayCall += CreateMissingScenes;
    }

    [MenuItem(CreateScenesMenuPath)]
    private static void CreateScenesFromMenu()
    {
        if (HasUntitledScene())
        {
            EditorUtility.DisplayDialog(
                "Escena sin guardar",
                "Unity tiene una escena sin guardar. Guárdala o ciérrala y vuelve a ejecutar este comando para generar el juego.",
                "Aceptar");
            return;
        }

        CreateMissingScenes();
        if (AssetFileExists(MainMenuPath) && AssetFileExists(LevelPath))
        {
            EditorUtility.DisplayDialog(
                "Juego de plataformas",
                "Las escenas MainMenu y Level1 están listas y configuradas en Build Settings.",
                "Aceptar");
        }
        else
        {
            EditorUtility.DisplayDialog(
                "No se pudieron generar las escenas",
                "Revisa la ventana Console de Unity para ver el error.",
                "Aceptar");
        }
    }

    private static void CreateMissingScenes()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += CreateMissingScenes;
            return;
        }

        if (HasUntitledScene())
        {
            Debug.LogWarning(
                "El juego no se generó porque Unity tiene una escena sin guardar. Guárdala o ciérrala y ejecuta Tools > Plataformas 2D > Crear escenas del juego.");
            return;
        }

        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Platformer/Scenes"));
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Platformer/Art"));
        if (!EnsureSprites())
        {
            return;
        }

        Scene menuScene = default;
        bool menuSceneOpen = false;

        if (!AssetFileExists(MainMenuPath))
        {
            menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(menuScene);
            menuSceneOpen = true;
            BuildMainMenuScene();
            EditorSceneManager.SaveScene(menuScene, MainMenuPath);
        }

        if (!AssetFileExists(LevelPath))
        {
            Scene levelScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(levelScene);
            BuildLevelScene();
            EditorSceneManager.SaveScene(levelScene, LevelPath);

            if (menuSceneOpen)
            {
                EditorSceneManager.SetActiveScene(menuScene);
            }

            EditorSceneManager.CloseScene(levelScene, true);
        }

        ConfigureBuildScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (menuSceneOpen)
        {
            EditorSceneManager.SetActiveScene(menuScene);
        }
    }

    private static bool EnsureSprites()
    {
        playerIdleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlayerSpritePath);
        if (playerIdleSprite == null)
        {
            Debug.LogError($"Could not load the player sprite at {PlayerSpritePath}.");
            return false;
        }

        if (AssetFileExists(SpriteAssetPath))
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SpriteAssetPath);
            pixelSprite = assets.OfType<Sprite>().FirstOrDefault(sprite => sprite.name == "PlatformerPixel");
            spikeSprite = assets.OfType<Sprite>().FirstOrDefault(sprite => sprite.name == "PlatformerSpike");
            if (pixelSprite != null && spikeSprite != null)
            {
                return true;
            }

            AssetDatabase.DeleteAsset(SpriteAssetPath);
        }

        Texture2D texture = new Texture2D(64, 32, TextureFormat.RGBA32, false)
        {
            name = "PlatformerSprites",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        Color[] pixels = new Color[64 * 32];
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                pixels[y * 64 + x] = Color.white;
            }

            int halfWidth = Mathf.RoundToInt((31 - y) * 0.5f);
            for (int x = 32 + 16 - halfWidth; x <= Mathf.Min(63, 32 + 16 + halfWidth); x++)
            {
                pixels[y * 64 + x] = Color.white;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        AssetDatabase.CreateAsset(texture, SpriteAssetPath);

        pixelSprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        pixelSprite.name = "PlatformerPixel";
        AssetDatabase.AddObjectToAsset(pixelSprite, texture);

        spikeSprite = Sprite.Create(texture, new Rect(32, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        spikeSprite.name = "PlatformerSpike";
        AssetDatabase.AddObjectToAsset(spikeSprite, texture);
        AssetDatabase.SaveAssets();
        return true;
    }

    private static void BuildMainMenuScene()
    {
        Camera camera = CreateCamera(new Color(0.035f, 0.075f, 0.12f));
        CreateBackgroundMusic(camera.gameObject);
        Canvas canvas = CreateCanvas("Main Menu Canvas");
        CreateEventSystem();

        GameObject menuPanel = CreatePanel(canvas.transform, "Main Menu Panel", new Vector2(620f, 790f),
            new Color(0.055f, 0.11f, 0.17f, 0.96f));
        AddText(menuPanel.transform, "Eyebrow", "PLATAFORMAS · NIVEL 01",
            new Vector2(0f, 305f), new Vector2(500f, 35f), 18, new Color(0.39f, 0.9f, 0.83f));
        AddText(menuPanel.transform, "Game Title", "SALTO\nDE AVENTURA",
            new Vector2(0f, 205f), new Vector2(540f, 155f), 58, Color.white, FontStyle.Bold);
        AddText(menuPanel.transform, "Subtitle", "Cruza las plataformas y encuentra la puerta",
            new Vector2(0f, 105f), new Vector2(520f, 42f), 19, new Color(0.73f, 0.82f, 0.9f));

        Button startButton = CreateButton(menuPanel.transform, "Start Button", "EMPEZAR PARTIDA",
            new Vector2(0f, 5f), new Vector2(390f, 68f), new Color(0.1f, 0.75f, 0.66f));
        Button optionsButton = CreateButton(menuPanel.transform, "Options Button", "OPCIONES",
            new Vector2(0f, -82f), new Vector2(390f, 68f), new Color(0.12f, 0.25f, 0.34f));
        Button quitButton = CreateButton(menuPanel.transform, "Quit Button", "SALIR",
            new Vector2(0f, -169f), new Vector2(390f, 68f), new Color(0.12f, 0.25f, 0.34f));
        Text progressText = AddText(menuPanel.transform, "Progress Text", "TU AVENTURA EMPIEZA AQUÍ",
            new Vector2(0f, -270f), new Vector2(520f, 40f), 16, new Color(0.62f, 0.75f, 0.82f));

        GameObject optionsPanel = CreatePanel(canvas.transform, "Options Panel", new Vector2(620f, 540f),
            new Color(0.055f, 0.11f, 0.17f, 0.99f));
        AddText(optionsPanel.transform, "Options Title", "OPCIONES",
            new Vector2(0f, 175f), new Vector2(520f, 80f), 42, Color.white, FontStyle.Bold);
        AddText(optionsPanel.transform, "Volume Label", "VOLUMEN GENERAL",
            new Vector2(-105f, 55f), new Vector2(320f, 48f), 20, new Color(0.73f, 0.82f, 0.9f));
        Text volumeValueText = AddText(optionsPanel.transform, "Volume Value", "100%",
            new Vector2(205f, 55f), new Vector2(100f, 48f), 20, new Color(0.39f, 0.9f, 0.83f), FontStyle.Bold);
        Slider volumeSlider = CreateVolumeSlider(optionsPanel.transform);
        Button closeOptionsButton = CreateButton(optionsPanel.transform, "Back Button", "VOLVER",
            new Vector2(0f, -150f), new Vector2(340f, 64f), new Color(0.1f, 0.75f, 0.66f));
        optionsPanel.SetActive(false);

        GameObject menuManager = new GameObject("Main Menu");
        MainMenuController menuController = menuManager.AddComponent<MainMenuController>();
        SetReference(menuController, "startButton", startButton);
        SetReference(menuController, "optionsButton", optionsButton);
        SetReference(menuController, "quitButton", quitButton);
        SetReference(menuController, "closeOptionsButton", closeOptionsButton);
        SetReference(menuController, "optionsPanel", optionsPanel);
        SetReference(menuController, "progressText", progressText);

        VolumeSliderController volumeController = optionsPanel.AddComponent<VolumeSliderController>();
        SetReference(volumeController, "volumeSlider", volumeSlider);
        SetReference(volumeController, "valueText", volumeValueText);
    }

    private static void BuildLevelScene()
    {
        Camera camera = CreateCamera(new Color(0.035f, 0.075f, 0.12f));
        CreateBackgroundMusic(camera.gameObject);
        CreateEventSystem();

        CreateSpriteObject("Distant Ridge 1", new Vector2(9f, -1.5f), new Vector2(19f, 7f),
            new Color(0.075f, 0.16f, 0.22f), spikeSprite, -5, 5f);
        CreateSpriteObject("Distant Ridge 2", new Vector2(30f, -1.4f), new Vector2(24f, 6f),
            new Color(0.07f, 0.13f, 0.2f), spikeSprite, -4, 5f);

        CreatePlatform("Starting Ground", -1.5f, -3.65f, 13f, 0.9f);
        CreatePlatform("Platform 2", 8.5f, -3.65f, 5f, 0.9f);
        CreatePlatform("Platform 3", 15f, -3.65f, 7f, 0.9f);
        CreatePlatform("Platform 4", 23f, -3.65f, 8f, 0.9f);
        CreatePlatform("Platform 5", 31f, -3.65f, 8f, 0.9f);
        CreatePlatform("Finish Ground", 39f, -3.65f, 10f, 0.9f);

        CreatePlatform("Raised Platform 1", 9.5f, -1.75f, 2.8f, 0.38f);
        CreatePlatform("Raised Platform 2", 16.4f, -1.45f, 2.5f, 0.38f);
        CreatePlatform("Raised Platform 3", 25.8f, -1.9f, 3.2f, 0.38f);
        CreatePlatform("Raised Platform 4", 34.4f, -1.45f, 2.5f, 0.38f);
        CreatePlatform("Raised Platform 5", 40f, -1.9f, 3.2f, 0.38f);

        CreateSpikeGroup(2.6f, -3.07f, 3);
        CreateSpikeGroup(7.5f, -3.07f, 2);
        CreateSpikeGroup(13.4f, -3.07f, 3);
        CreateSpikeGroup(21.3f, -3.07f, 3);
        CreateSpikeGroup(30.1f, -3.07f, 3);
        CreateSpikeGroup(36.4f, -3.07f, 2);

        CreatePlayerAndGoal(camera);
        CreateLevelHud();
    }

    private static void CreatePlayerAndGoal(Camera camera)
    {
        GameObject spawnObject = new GameObject("Player Spawn");
        spawnObject.transform.position = new Vector3(-6f, -2.55f, 0f);

        GameObject player = CreateSpriteObject("Player", spawnObject.transform.position,
            new Vector2(0.78f, 0.73333335f), Color.white, playerIdleSprite, 10);
        BoxCollider2D playerCollider = player.AddComponent<BoxCollider2D>();
        playerCollider.size = new Vector2(0.72f, 1f);
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 3f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        GameObject manager = new GameObject("Level Controller");
        LevelController levelController = manager.AddComponent<LevelController>();
        PlatformerPlayerController playerController = player.AddComponent<PlatformerPlayerController>();
        SetReference(playerController, "spawnPoint", spawnObject.transform);
        SetReference(playerController, "levelController", levelController);

        GameObject cameraObject = camera.gameObject;
        CameraFollow2D follow = cameraObject.AddComponent<CameraFollow2D>();
        SetReference(follow, "target", player.transform);
        SetFloat(follow, "minX", 0f);
        SetFloat(follow, "maxX", 37f);

        CreateSpriteObject("Left Safety Wall", new Vector2(-8.4f, -1f), new Vector2(0.5f, 20f),
            new Color(0.12f, 0.25f, 0.34f), pixelSprite, -1).AddComponent<BoxCollider2D>();

        GameObject door = CreateSpriteObject("Exit Door", new Vector2(43.1f, -2.25f),
            new Vector2(1.05f, 1.7f), new Color(0.13f, 0.45f, 0.48f), pixelSprite, 2);
        BoxCollider2D doorCollider = door.AddComponent<BoxCollider2D>();
        doorCollider.isTrigger = true;
        GoalDoor goalDoor = door.AddComponent<GoalDoor>();
        SetReference(goalDoor, "levelController", levelController);

        CreateSpriteObject("Door Glass", new Vector2(43.1f, -2.2f), new Vector2(0.65f, 1.18f),
            new Color(0.1f, 0.23f, 0.31f), pixelSprite, 3);
        CreateSpriteObject("Door Handle", new Vector2(43.34f, -2.32f), new Vector2(0.08f, 0.08f),
            new Color(0.96f, 0.75f, 0.32f), pixelSprite, 4);
    }

    private static void CreateLevelHud()
    {
        Canvas canvas = CreateCanvas("Level HUD");
        GameObject topBar = CreatePanel(canvas.transform, "Top Bar", new Vector2(1460f, 92f),
            new Color(0.055f, 0.11f, 0.17f, 0.9f));
        SetRect(topBar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -62f), new Vector2(1460f, 92f));

        AddText(topBar.transform, "Level Title", "NIVEL 1  /  EL PRIMER SALTO",
            new Vector2(-450f, 0f), new Vector2(540f, 48f), 20, new Color(0.39f, 0.9f, 0.83f), FontStyle.Bold);
        AddText(topBar.transform, "Controls", "MOVER: A/D O ←/→     SALTAR: ESPACIO",
            new Vector2(90f, 0f), new Vector2(600f, 48f), 17, new Color(0.8f, 0.87f, 0.91f));
        Text deathsText = AddText(topBar.transform, "Deaths", "CAÍDAS: 0",
            new Vector2(585f, 0f), new Vector2(180f, 48f), 17, Color.white, FontStyle.Bold);

        GameObject completionPanel = CreatePanel(canvas.transform, "Completion Panel", new Vector2(700f, 475f),
            new Color(0.055f, 0.11f, 0.17f, 0.99f));
        AddText(completionPanel.transform, "Completion Title", "¡NIVEL COMPLETADO!",
            new Vector2(0f, 135f), new Vector2(620f, 80f), 38, new Color(0.39f, 0.9f, 0.83f), FontStyle.Bold);
        AddText(completionPanel.transform, "Completion Detail", "Tu progreso se ha guardado.",
            new Vector2(0f, 55f), new Vector2(600f, 42f), 20, Color.white);
        Button returnButton = CreateButton(completionPanel.transform, "Return Button", "VOLVER AL MENÚ",
            new Vector2(0f, -45f), new Vector2(390f, 64f), new Color(0.1f, 0.75f, 0.66f));
        Button retryButton = CreateButton(completionPanel.transform, "Retry Button", "REPETIR NIVEL",
            new Vector2(0f, -128f), new Vector2(390f, 64f), new Color(0.12f, 0.25f, 0.34f));
        completionPanel.SetActive(false);

        LevelController levelController = GameObject.Find("Level Controller").GetComponent<LevelController>();
        SetReference(levelController, "completionPanel", completionPanel);
        SetReference(levelController, "returnToMenuButton", returnButton);
        SetReference(levelController, "retryButton", retryButton);
        SetReference(levelController, "deathsText", deathsText);
    }

    private static void CreateSpikeGroup(float startX, float y, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float x = startX + i * 0.72f;
            GameObject spike = CreateSpriteObject($"Spike {startX:0}-{i + 1}", new Vector2(x, y),
                new Vector2(0.72f, 0.72f), new Color(1f, 0.35f, 0.4f), spikeSprite, 3);
            PolygonCollider2D collider = spike.AddComponent<PolygonCollider2D>();
            collider.isTrigger = true;
            collider.SetPath(0, new[]
            {
                new Vector2(-0.5f, -0.5f),
                new Vector2(0.5f, -0.5f),
                new Vector2(0f, 0.5f)
            });
            spike.AddComponent<SpikeHazard>();
        }
    }

    private static void CreatePlatform(string name, float x, float y, float width, float height)
    {
        GameObject platform = CreateSpriteObject(name, new Vector2(x, y), new Vector2(width, height),
            new Color(0.12f, 0.25f, 0.34f), pixelSprite, 0);
        platform.AddComponent<BoxCollider2D>();
        CreateSpriteObject($"{name} Top", new Vector2(x, y + height * 0.42f),
            new Vector2(width, 0.12f), new Color(0.1f, 0.75f, 0.66f), pixelSprite, 1);
    }

    private static GameObject CreateSpriteObject(
        string name,
        Vector2 position,
        Vector2 size,
        Color color,
        Sprite sprite,
        int sortingOrder,
        float z = 0f)
    {
        GameObject gameObject = new GameObject(name);
        gameObject.transform.position = new Vector3(position.x, position.y, z);
        gameObject.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return gameObject;
    }

    private static Camera CreateCamera(Color backgroundColor)
    {
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.backgroundColor = backgroundColor;
        camera.clearFlags = CameraClearFlags.SolidColor;
        return camera;
    }

    private static Canvas CreateCanvas(string name)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static void CreateEventSystem()
    {
        new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private static void CreateBackgroundMusic(GameObject cameraObject)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicAssetPath);
        if (clip == null)
        {
            Debug.LogError($"No se pudo cargar la música del juego: {MusicAssetPath}");
            return;
        }

        AudioSource audioSource = cameraObject.AddComponent<AudioSource>();
        audioSource.clip = clip;
        audioSource.loop = true;
        audioSource.playOnAwake = true;
        audioSource.volume = 0.25f;
        audioSource.spatialBlend = 0f;
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, size);
        Image image = panel.GetComponent<Image>();
        image.sprite = pixelSprite;
        image.color = color;
        return panel;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        Vector2 size,
        Color color)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), position, size);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = pixelSprite;
        image.color = color;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.15f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.15f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        AddText(buttonObject.transform, "Label", label, Vector2.zero, size, 20, Color.white, FontStyle.Bold);
        return button;
    }

    private static Text AddText(
        Transform parent,
        string name,
        string value,
        Vector2 position,
        Vector2 size,
        int fontSize,
        Color color,
        FontStyle style = FontStyle.Normal)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        SetRect(textObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), position, size);
        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static Slider CreateVolumeSlider(Transform parent)
    {
        GameObject sliderObject = new GameObject("Volume Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
        sliderObject.transform.SetParent(parent, false);
        SetRect(sliderObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(430f, 28f));
        Image track = sliderObject.GetComponent<Image>();
        track.sprite = pixelSprite;
        track.color = new Color(0.12f, 0.25f, 0.34f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);
        SetRect(fillArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        GameObject fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(fillArea.transform, false);
        SetRect(fillObject.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            new Vector2(4f, 4f), new Vector2(-8f, -8f));
        Image fillImage = fillObject.GetComponent<Image>();
        fillImage.sprite = pixelSprite;
        fillImage.color = new Color(0.1f, 0.75f, 0.66f);

        GameObject handleArea = new GameObject("Handle Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);
        SetRect(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(handleArea.transform, false);
        SetRect(handleObject.GetComponent<RectTransform>(), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), Vector2.zero, new Vector2(24f, 38f));
        Image handleImage = handleObject.GetComponent<Image>();
        handleImage.sprite = pixelSprite;
        handleImage.color = Color.white;

        Slider slider = sliderObject.GetComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fillObject.GetComponent<RectTransform>();
        slider.handleRect = handleObject.GetComponent<RectTransform>();
        slider.targetGraphic = handleImage;
        return slider;
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        serializedObject.FindProperty(propertyName).objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        serializedObject.FindProperty(propertyName).floatValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureBuildScenes()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MainMenuPath, true),
            new EditorBuildSettingsScene(LevelPath, true)
        };

        foreach (EditorBuildSettingsScene existingScene in EditorBuildSettings.scenes)
        {
            if (existingScene.path != MainMenuPath && existingScene.path != LevelPath)
            {
                scenes.Add(existingScene);
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static bool AssetFileExists(string assetPath)
    {
        string projectPath = Directory.GetParent(Application.dataPath).FullName;
        string absolutePath = Path.Combine(projectPath, assetPath.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(absolutePath);
    }

    private static bool HasUntitledScene()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.IsValid() && string.IsNullOrEmpty(scene.path))
            {
                return true;
            }
        }

        return false;
    }
}
