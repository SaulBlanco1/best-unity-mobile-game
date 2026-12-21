using System;
using System.Collections.Generic;
using System.Globalization;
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
    private const string EnvironmentPath = RootPath + "/Art/Environment";
    private const string RockTilePath = EnvironmentPath + "/CastleRockTile.png";
    private const string RockCapPath = EnvironmentPath + "/CastleRockCap.png";
    private const string LavaPath = EnvironmentPath + "/CastleLava.asset";
    private const string LavaFlowPath = EnvironmentPath + "/CastleLavaFlow.asset";
    private const string SewerGratePath = EnvironmentPath + "/CastleSewerGrate.png";
    private const string SewerSmokePath = EnvironmentPath + "/CastleSewerSmoke.asset";
    private const string CastleEntranceDoorPath = EnvironmentPath + "/CastleEntranceDoor.png";
    private const string CastleInteriorBackgroundPath = EnvironmentPath + "/CastleInteriorBackground.png";
    private const float StartingGroundLeftEdgeX = -8.65f;
    private const float StartingGroundRightEdgeX = 5f;
    private const float StartingGroundWidth = StartingGroundRightEdgeX - StartingGroundLeftEdgeX;
    private const float StartingGroundCenterX = (StartingGroundLeftEdgeX + StartingGroundRightEdgeX) * 0.5f;
    private const float SewerGrateVerticalScale = 0.73f;
    private const float SewerVentPositionY = -3.07f;
    // Aligns the artwork's lower threshold row, rather than the sprite's stone footing.
    private const float CastleEntranceDoorFloorInsetPixels = 23f;
    private const string PlayerSpritePath = RootPath + "/Art/Resources/PlayerSprites/GamerPlayerIdle.png";
    private const string MusicAssetPath = "Assets/SourceFiles/SoundFX/Music_Ethereal.ogg";
    private const string CreateScenesMenuPath = "Tools/Plataformas 2D/Crear escenas del juego";
    private const string RebuildLevelMenuPath = "Tools/Plataformas 2D/Regenerar Level1";

    private static Sprite pixelSprite;
    private static Sprite spikeSprite;
    private static Sprite playerIdleSprite;
    private static Sprite rockTileSprite;
    private static Sprite rockCapSprite;
    private static Sprite lavaSprite;
    private static Sprite lavaFlowSprite;
    private static Sprite sewerGrateSprite;
    private static Sprite sewerSmokeSprite;
    private static Sprite castleEntranceDoorSprite;
    private static Sprite castleInteriorBackgroundSprite;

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

    [MenuItem(RebuildLevelMenuPath)]
    private static void RebuildLevelSceneFromMenu()
    {
        if (HasUntitledScene() || HasDirtyScene())
        {
            EditorUtility.DisplayDialog(
                "Escena sin guardar",
                "Guarda o cierra las escenas sin guardar antes de regenerar Level1.",
                "Aceptar");
            return;
        }

        if (EditorUtility.DisplayDialog(
                "Regenerar Level1",
                "Se actualizarán el fondo y las plataformas de Level1; el resto del nivel se conservará.",
                "Regenerar",
                "Cancelar"))
        {
            RebuildLevelSceneForAutomation();
        }
    }

    public static void RebuildLevelSceneForAutomation()
    {
        if (HasDirtyScene())
        {
            throw new InvalidOperationException(
                "Could not rebuild Level1 while a modified scene is open. Save or close it first.");
        }

        if (!AssetFileExists(LevelPath))
        {
            throw new InvalidOperationException($"Could not find the level scene at {LevelPath}.");
        }

        if (!EnsureSprites())
        {
            throw new InvalidOperationException("The level scene could not be rebuilt because its sprites are unavailable.");
        }

        Scene levelScene = EditorSceneManager.OpenScene(LevelPath, OpenSceneMode.Single);
        try
        {
            ApplyCastleEnvironment();
            if (!EditorSceneManager.SaveScene(levelScene, LevelPath))
            {
                throw new InvalidOperationException($"Could not save the updated level scene at {LevelPath}.");
            }
        }
        catch
        {
            EditorSceneManager.OpenScene(LevelPath, OpenSceneMode.Single);
            throw;
        }

        ConfigureBuildScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Updated the castle environment in {LevelPath}.");
    }

    private static void ApplyCastleEnvironment()
    {
        Camera camera = GameObject.Find("Main Camera")?.GetComponent<Camera>();
        if (camera == null)
        {
            throw new InvalidOperationException("Could not find the Main Camera in Level1.");
        }

        camera.backgroundColor = new Color(0.045f, 0.035f, 0.075f);

        GameObject castleBackground = GameObject.Find("Castle Interior Background");
        if (castleBackground == null)
        {
            castleBackground = GameObject.Find("Castle Wall");
            if (castleBackground == null)
            {
                castleBackground = GameObject.Find("Distant Ridge 1");
            }

            if (castleBackground != null)
            {
                castleBackground.name = "Castle Interior Background";
            }
        }

        if (castleBackground == null)
        {
            castleBackground = CreateTiledSpriteObject(
                "Castle Interior Background", new Vector2(18f, 0f), new Vector2(64f, 10f),
                Color.white, castleInteriorBackgroundSprite, -20, 5f);
        }

        ConfigureTiledSpriteObject(
            castleBackground, new Vector2(18f, 0f), new Vector2(64f, 10f), Color.white,
            castleInteriorBackgroundSprite, -20, 5f);

        GameObject oldRidge = GameObject.Find("Distant Ridge 2");
        if (oldRidge != null)
        {
            UnityEngine.Object.DestroyImmediate(oldRidge);
        }

        GameObject abyss = GameObject.Find("Abyss");
        if (abyss == null)
        {
            abyss = CreateSpriteObject(
                "Abyss", new Vector2(18f, -5.05f), new Vector2(64f, 2.1f),
                new Color(0.035f, 0.028f, 0.055f), pixelSprite, -19, 4f);
        }
        else
        {
            abyss.transform.position = new Vector3(18f, -5.05f, 4f);
            abyss.transform.localScale = new Vector3(64f, 2.1f, 1f);
            SpriteRenderer renderer = abyss.GetComponent<SpriteRenderer>();
            renderer.sprite = pixelSprite;
            renderer.color = new Color(0.035f, 0.028f, 0.055f);
            renderer.sortingOrder = -19;
        }

        ConfigureExistingPlatform(
            "Starting Ground", StartingGroundCenterX, -3.65f, StartingGroundWidth, 0.9f);
        ConfigureExistingPlatform("Platform 2", 8.5f, -3.65f, 4f, 0.9f);
        ConfigureExistingPlatform("Platform 3", 15f, -3.65f, 6f, 0.9f);
        ConfigureExistingPlatform("Platform 4", 23f, -3.65f, 7f, 0.9f);
        ConfigureExistingPlatform("Platform 5", 31f, -3.65f, 7f, 0.9f);
        ConfigureExistingPlatform("Finish Ground", 40.5f, -3.65f, 8f, 0.9f);
        ConfigureExistingPlatform("Raised Platform 1", 9.5f, -1.75f, 2.8f, 0.38f);
        ConfigureExistingPlatform("Raised Platform 2", 16.4f, -1.45f, 2.5f, 0.38f);
        ConfigureExistingPlatform("Raised Platform 3", 25.8f, -1.9f, 3.2f, 0.38f);
        ConfigureExistingPlatform("Raised Platform 4", 34.4f, -1.45f, 2.5f, 0.38f);
        ConfigureExistingPlatform("Raised Platform 5", 40f, -1.9f, 3.2f, 0.38f);

        ConfigureCastleEntrance();

        ConfigureLavaPit(5f, 6.5f);
        ConfigureLavaPit(10.5f, 12f);
        ConfigureLavaPit(18f, 19.5f);
        ConfigureLavaPit(26.5f, 27.5f);
        ConfigureLavaPit(34.5f, 36.5f);

        UpdateSewerVentGroup(2.6f, 2.6f, 3);
        UpdateSewerVentGroup(7.5f, 7.5f, 2);
        UpdateSewerVentGroup(13.4f, 13.4f, 3);
        UpdateSewerVentGroup(21.3f, 21.3f, 3);
        UpdateSewerVentGroup(30.1f, 30.1f, 3);
        UpdateSewerVentGroup(36.4f, 38f, 2);

        Text levelTitle = GameObject.Find("Level Title")?.GetComponent<Text>();
        if (levelTitle != null)
        {
            levelTitle.text = "NIVEL 1  /  CASTILLO DE LAVA";
        }
    }

    private static void ConfigureCastleEntrance()
    {
        GameObject leftSafetyWall = GameObject.Find("Left Safety Wall");
        if (leftSafetyWall == null)
        {
            throw new InvalidOperationException("Could not find the left level boundary in Level1.");
        }

        SpriteRenderer safetyWallRenderer = leftSafetyWall.GetComponent<SpriteRenderer>();
        if (safetyWallRenderer != null)
        {
            safetyWallRenderer.enabled = false;
        }

        SpriteRenderer groundRenderer = StartingGroundRenderer;
        float doorFloorInset =
            CastleEntranceDoorFloorInsetPixels / castleEntranceDoorSprite.pixelsPerUnit;
        Vector2 doorPosition = new Vector2(
            -7f,
            groundRenderer.bounds.max.y + castleEntranceDoorSprite.bounds.extents.y - doorFloorInset);
        GameObject door = GameObject.Find("Castle Entrance Door");
        if (door == null)
        {
            door = CreateSpriteObject(
                "Castle Entrance Door", doorPosition, Vector2.one, Color.white, castleEntranceDoorSprite, -19);
            return;
        }

        door.transform.position = doorPosition;
        door.transform.localScale = Vector3.one;
        SpriteRenderer doorRenderer = door.GetComponent<SpriteRenderer>();
        if (doorRenderer == null)
        {
            doorRenderer = door.AddComponent<SpriteRenderer>();
        }

        doorRenderer.sprite = castleEntranceDoorSprite;
        doorRenderer.color = Color.white;
        doorRenderer.sortingOrder = -19;
        doorRenderer.drawMode = SpriteDrawMode.Simple;
    }

    private static SpriteRenderer StartingGroundRenderer
    {
        get
        {
            GameObject startingGround = GameObject.Find("Starting Ground");
            SpriteRenderer renderer =
                startingGround == null ? null : startingGround.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                throw new InvalidOperationException("Could not find the starting ground in Level1.");
            }

            return renderer;
        }
    }

    private static void ConfigureExistingPlatform(string name, float x, float y, float width, float height)
    {
        GameObject platform = GameObject.Find(name);
        if (platform == null)
        {
            throw new InvalidOperationException($"Could not find the platform '{name}' in Level1.");
        }

        Vector2 size = new Vector2(width, height);
        ConfigureTiledSpriteObject(platform, new Vector2(x, y), size, Color.white, rockTileSprite, 0);

        BoxCollider2D collider = platform.GetComponent<BoxCollider2D>();
        if (collider == null)
        {
            collider = platform.AddComponent<BoxCollider2D>();
        }

        collider.isTrigger = false;
        collider.offset = Vector2.zero;
        collider.size = size;

        float capHeight = Mathf.Min(height, 0.18f);
        string capName = $"{name} Top";
        GameObject cap = GameObject.Find(capName);
        if (cap == null)
        {
            cap = CreateTiledSpriteObject(
                capName,
                new Vector2(x, y + height * 0.5f - capHeight * 0.5f),
                new Vector2(width, capHeight),
                Color.white,
                rockCapSprite,
                1);
        }
        else
        {
            ConfigureTiledSpriteObject(
                cap,
                new Vector2(x, y + height * 0.5f - capHeight * 0.5f),
                new Vector2(width, capHeight),
                Color.white,
                rockCapSprite,
                1);
        }
    }

    private static void ConfigureLavaPit(float leftX, float rightX)
    {
        string pitName = $"Lava Pit {FormatCoordinateForName(leftX)}";
        float width = rightX - leftX;
        Vector2 center = new Vector2((leftX + rightX) * 0.5f, -4.4f);
        GameObject lava = GameObject.Find(pitName);
        if (lava == null)
        {
            lava = CreateTiledSpriteObject(
                pitName, center, new Vector2(width, 0.45f), Color.white, lavaSprite, 2);
        }
        else
        {
            ConfigureTiledSpriteObject(
                lava, center, new Vector2(width, 0.45f), Color.white, lavaSprite, 2);
        }

        BoxCollider2D collider = lava.GetComponent<BoxCollider2D>();
        if (collider == null)
        {
            collider = lava.AddComponent<BoxCollider2D>();
        }

        collider.isTrigger = true;
        collider.offset = Vector2.zero;
        collider.size = new Vector2(width, 0.5f);

        if (lava.GetComponent<LavaHazard>() == null)
        {
            lava.AddComponent<LavaHazard>();
        }

        ConfigureLavaFlowLayer(lava);
    }

    private static void ConfigureLavaFlowLayer(GameObject lava)
    {
        Transform flowTransform = lava.transform.Find("Lava Flow");
        GameObject flow = flowTransform == null ? new GameObject("Lava Flow") : flowTransform.gameObject;
        if (flowTransform == null)
        {
            flow.transform.SetParent(lava.transform, false);
        }

        flow.transform.localPosition = Vector3.zero;
        flow.transform.localScale = Vector3.one;
        SpriteRenderer renderer = flow.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = flow.AddComponent<SpriteRenderer>();
        }

        renderer.sprite = lavaFlowSprite;
        renderer.color = Color.white;
        renderer.sortingOrder = 3;
        renderer.drawMode = SpriteDrawMode.Simple;
    }

    private static void UpdateSewerVentGroup(float originalStartX, float currentStartX, int count)
    {
        for (int i = 0; i < count; i++)
        {
            string originalSpikeName = $"Spike {FormatCoordinateForName(originalStartX)}-{i + 1}";
            string currentSpikeName = $"Spike {FormatCoordinateForName(currentStartX)}-{i + 1}";
            string ventName = $"Sewer Vent {FormatCoordinateForName(currentStartX)}-{i + 1}";
            GameObject vent = GameObject.Find(ventName);
            GameObject spike = GameObject.Find(originalSpikeName) ?? GameObject.Find(currentSpikeName);
            if (vent == null && spike == null)
            {
                throw new InvalidOperationException(
                    $"Could not find either the old spike '{originalSpikeName}' or its sewer vent '{ventName}' in Level1.");
            }

            if (spike != null)
            {
                UnityEngine.Object.DestroyImmediate(spike);
            }

            if (vent == null)
            {
                vent = new GameObject(ventName);
            }

            ConfigureSewerVent(vent, new Vector2(currentStartX + i * 0.72f, SewerVentPositionY));
        }
    }

    private static void CreateSewerVentGroup(float startX, float y, int count)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject vent = new GameObject($"Sewer Vent {FormatCoordinateForName(startX)}-{i + 1}");
            ConfigureSewerVent(vent, new Vector2(startX + i * 0.72f, y));
        }
    }

    private static void ConfigureSewerVent(GameObject vent, Vector2 position)
    {
        vent.transform.position = new Vector3(position.x, position.y, 0f);
        vent.transform.localScale = Vector3.one;

        ParticleSystem oldSmoke = vent.GetComponent<ParticleSystem>();
        if (oldSmoke != null)
        {
            UnityEngine.Object.DestroyImmediate(oldSmoke);
        }

        ParticleSystemRenderer oldParticleRenderer = vent.GetComponent<ParticleSystemRenderer>();
        if (oldParticleRenderer != null)
        {
            UnityEngine.Object.DestroyImmediate(oldParticleRenderer);
        }

        SpriteRenderer oldRenderer = vent.GetComponent<SpriteRenderer>();
        if (oldRenderer != null)
        {
            UnityEngine.Object.DestroyImmediate(oldRenderer);
        }

        Transform grateTransform = vent.transform.Find("Sewer Grate");
        GameObject grate = grateTransform == null ? new GameObject("Sewer Grate") : grateTransform.gameObject;
        if (grateTransform == null)
        {
            grate.transform.SetParent(vent.transform, false);
        }

        grate.transform.localScale = new Vector3(0.72f, SewerGrateVerticalScale, 1f);
        float grateCenterY = StartingGroundRenderer.bounds.max.y -
                             sewerGrateSprite.bounds.extents.y * SewerGrateVerticalScale;
        grate.transform.localPosition =
            new Vector3(0f, grateCenterY - vent.transform.position.y, 0f);
        SpriteRenderer grateRenderer = grate.GetComponent<SpriteRenderer>();
        if (grateRenderer == null)
        {
            grateRenderer = grate.AddComponent<SpriteRenderer>();
        }

        grateRenderer.sprite = sewerGrateSprite;
        grateRenderer.color = Color.white;
        grateRenderer.sortingOrder = 3;
        grateRenderer.drawMode = SpriteDrawMode.Simple;

        BoxCollider2D collider = vent.GetComponent<BoxCollider2D>();
        if (collider == null)
        {
            collider = vent.AddComponent<BoxCollider2D>();
        }

        collider.isTrigger = true;
        collider.offset = new Vector2(0f, 0.32f);
        collider.size = new Vector2(0.72f, 0.72f);

        if (vent.GetComponent<SewerVentHazard>() == null)
        {
            vent.AddComponent<SewerVentHazard>();
        }

        ConfigureVentSmoke(vent);
    }

    private static void ConfigureVentSmoke(GameObject vent)
    {
        Transform smokeTransform = vent.transform.Find("Smoke Puffs");
        GameObject smoke = smokeTransform == null ? new GameObject("Smoke Puffs") : smokeTransform.gameObject;
        if (smokeTransform == null)
        {
            smoke.transform.SetParent(vent.transform, false);
        }

        smoke.transform.localPosition = Vector3.zero;
        smoke.transform.localScale = Vector3.one;
        for (int i = 0; i < 3; i++)
        {
            string puffName = $"Smoke Puff {i + 1}";
            Transform puffTransform = smoke.transform.Find(puffName);
            GameObject puff = puffTransform == null ? new GameObject(puffName) : puffTransform.gameObject;
            if (puffTransform == null)
            {
                puff.transform.SetParent(smoke.transform, false);
            }

            puff.transform.localPosition = Vector3.zero;
            puff.transform.localScale = Vector3.one;
            SpriteRenderer renderer = puff.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = puff.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = sewerSmokeSprite;
            renderer.color = new Color(0.68f, 0.72f, 0.78f, 0f);
            renderer.sortingOrder = 4;
            renderer.drawMode = SpriteDrawMode.Simple;
        }
    }

    private static string FormatCoordinateForName(float coordinate)
    {
        int roundedCoordinate = coordinate < 0f
            ? Mathf.CeilToInt(coordinate - 0.5f)
            : Mathf.FloorToInt(coordinate + 0.5f);
        return roundedCoordinate.ToString(CultureInfo.InvariantCulture);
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
                return EnsureEnvironmentSprites();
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
        return EnsureEnvironmentSprites();
    }

    private static bool EnsureEnvironmentSprites()
    {
        if (!AssetDatabase.IsValidFolder(EnvironmentPath) &&
            string.IsNullOrEmpty(AssetDatabase.CreateFolder(RootPath + "/Art", "Environment")))
        {
            Debug.LogError($"Could not create the generated sprite folder at {EnvironmentPath}.");
            return false;
        }

        rockTileSprite = EnsureImportedSprite(
            RockTilePath, 64, 64, 64f, TextureWrapMode.Repeat);
        rockCapSprite = EnsureImportedSprite(
            RockCapPath, 64, 16, 64f, TextureWrapMode.Repeat);
        lavaSprite = EnsureGeneratedSprite(LavaPath, "CastleLava", 32, 16, GenerateLavaPixels());
        lavaFlowSprite = EnsureGeneratedSprite(
            LavaFlowPath, "CastleLavaFlow", 16, 8, GenerateLavaFlowPixels());
        sewerGrateSprite = EnsureImportedSprite(
            SewerGratePath, 64, 18, 64f, TextureWrapMode.Clamp);
        sewerSmokeSprite = EnsureGeneratedSprite(
            SewerSmokePath, "CastleSewerSmoke", 32, 32, GenerateSewerSmokePixels());
        castleEntranceDoorSprite = EnsureImportedSprite(
            CastleEntranceDoorPath, 128, 192, 32f, TextureWrapMode.Clamp);
        castleInteriorBackgroundSprite = EnsureCastleInteriorBackgroundSprite();

        return rockTileSprite != null && rockCapSprite != null && lavaSprite != null && lavaFlowSprite != null &&
               sewerGrateSprite != null && sewerSmokeSprite != null && castleEntranceDoorSprite != null &&
               castleInteriorBackgroundSprite != null;
    }

    private static Sprite EnsureCastleInteriorBackgroundSprite()
    {
        return EnsureImportedSprite(
            CastleInteriorBackgroundPath, 2048, 320, 32f, TextureWrapMode.Repeat);
    }

    private static Sprite EnsureImportedSprite(
        string assetPath,
        int width,
        int height,
        float pixelsPerUnit,
        TextureWrapMode wrapMode)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"Could not import the castle sprite at {assetPath}.");
            return null;
        }

        TextureImporterSettings textureSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(textureSettings);
        bool importerSettingsChanged =
            importer.textureType != TextureImporterType.Sprite ||
            importer.spriteImportMode != SpriteImportMode.Single ||
            importer.spritePixelsPerUnit != pixelsPerUnit ||
            importer.filterMode != FilterMode.Point ||
            importer.wrapMode != wrapMode ||
            importer.mipmapEnabled ||
            importer.textureCompression != TextureImporterCompression.Uncompressed ||
            !importer.alphaIsTransparency ||
            importer.maxTextureSize != 2048 ||
            textureSettings.spriteMeshType != SpriteMeshType.FullRect ||
            textureSettings.spriteAlignment != (int)SpriteAlignment.Center ||
            textureSettings.spritePivot != new Vector2(0.5f, 0.5f);
        if (importerSettingsChanged)
        {
            textureSettings.spriteMeshType = SpriteMeshType.FullRect;
            textureSettings.spriteAlignment = (int)SpriteAlignment.Center;
            textureSettings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(textureSettings);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = wrapMode;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (sprite == null ||
            texture == null ||
            texture.width != width ||
            texture.height != height ||
            texture.filterMode != FilterMode.Point ||
            texture.wrapMode != wrapMode ||
            Mathf.Abs(sprite.pixelsPerUnit - pixelsPerUnit) > 0.001f)
        {
            Debug.LogError($"The castle sprite at {assetPath} must be a {width}x{height} Sprite at {pixelsPerUnit} PPU.");
            return null;
        }

        return sprite;
    }

    private static Sprite EnsureGeneratedSprite(
        string assetPath,
        string spriteName,
        int width,
        int height,
        Color32[] pixels)
    {
        if (AssetFileExists(assetPath))
        {
            Sprite existingSprite = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .FirstOrDefault(sprite => sprite.name == spriteName);
            if (existingSprite != null)
            {
                Texture2D existingTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (existingTexture == null || existingTexture.width != width || existingTexture.height != height)
                {
                    Debug.LogError($"The generated texture at {assetPath} has an unexpected size.");
                    return null;
                }

                if (!existingTexture.GetPixels32().SequenceEqual(pixels))
                {
                    existingTexture.SetPixels32(pixels);
                    existingTexture.Apply();
                    EditorUtility.SetDirty(existingTexture);
                    AssetDatabase.SaveAssets();
                }

                if (existingSprite.vertices.Length == 4)
                {
                    return existingSprite;
                }

                AssetDatabase.RemoveObjectFromAsset(existingSprite);
                Sprite fullRectSprite = Sprite.Create(
                    existingTexture,
                    new Rect(0f, 0f, width, height),
                    new Vector2(0.5f, 0.5f),
                    32f,
                    0u,
                    SpriteMeshType.FullRect);
                fullRectSprite.name = spriteName;
                AssetDatabase.AddObjectToAsset(fullRectSprite, existingTexture);
                AssetDatabase.SaveAssets();
                return fullRectSprite;
            }

            Debug.LogError($"Could not find the generated sprite '{spriteName}' at {assetPath}.");
            return null;
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = spriteName,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat
        };
        texture.SetPixels32(pixels);
        texture.Apply();
        AssetDatabase.CreateAsset(texture, assetPath);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            32f,
            0u,
            SpriteMeshType.FullRect);
        sprite.name = spriteName;
        AssetDatabase.AddObjectToAsset(sprite, texture);
        AssetDatabase.SaveAssets();
        return sprite;
    }

    private static Color32[] GenerateLavaPixels()
    {
        Color32[] pixels = new Color32[32 * 16];
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                int wave = 10 + Mathf.RoundToInt(Mathf.Sin(x * Mathf.PI * 2f / 32f) * 2f);
                Color32 color = new Color32(0, 0, 0, 0);
                if (y <= wave)
                {
                    if (y >= wave - 2)
                    {
                        color = new Color32(255, 190, 65, 255);
                    }
                    else if (y >= wave - 5)
                    {
                        color = new Color32(242, 98, 37, 255);
                    }
                    else
                    {
                        color = new Color32(145, 35, 40, 255);
                    }

                    if (y == wave - 1 && x % 8 < 2)
                    {
                        color = new Color32(255, 230, 114, 255);
                    }
                }

                pixels[y * 32 + x] = color;
            }
        }

        return pixels;
    }

    private static Color32[] GenerateLavaFlowPixels()
    {
        const int width = 16;
        const int height = 8;
        Color32[] pixels = new Color32[width * height];
        Color32 bright = new Color32(255, 232, 123, 230);
        Color32 glow = new Color32(255, 147, 48, 190);
        Color32 trail = new Color32(240, 78, 35, 115);

        for (int x = 0; x < width; x++)
        {
            int waveY = 4 + Mathf.RoundToInt(Mathf.Sin(x * Mathf.PI * 2f / width) * 1.2f);
            if (x % 6 < 4)
            {
                pixels[waveY * width + x] = bright;
                if (waveY > 0)
                {
                    pixels[(waveY - 1) * width + x] = glow;
                }

                if (waveY > 1 && x % 6 < 2)
                {
                    pixels[(waveY - 2) * width + x] = trail;
                }
            }
        }

        return pixels;
    }

    private static Color32[] GenerateSewerSmokePixels()
    {
        const int width = 32;
        const int height = 32;
        Color32[] pixels = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float leftLobe = 1f - Mathf.Sqrt(
                    (x - 8f) * (x - 8f) / 81f + (y - 13f) * (y - 13f) / 100f);
                float centerLobe = 1f - Mathf.Sqrt(
                    (x - 16f) * (x - 16f) / 100f + (y - 19f) * (y - 19f) / 100f);
                float rightLobe = 1f - Mathf.Sqrt(
                    (x - 24f) * (x - 24f) / 81f + (y - 13f) * (y - 13f) / 100f);
                float topLobe = 1f - Mathf.Sqrt(
                    (x - 16f) * (x - 16f) / 64f + (y - 8f) * (y - 8f) / 64f);
                float texture = (Mathf.Sin(x * 1.7f + y * 0.9f) + Mathf.Sin(x * 0.6f - y * 1.4f)) * 0.025f;
                float coverage = Mathf.Max(Mathf.Max(leftLobe, centerLobe), Mathf.Max(rightLobe, topLobe)) + texture;
                if (coverage <= 0f)
                {
                    continue;
                }

                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(coverage * 1.8f) * 145f);
                pixels[y * width + x] = new Color32(150, 156, 166, alpha);
            }
        }

        return pixels;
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
        Camera camera = CreateCamera(new Color(0.045f, 0.035f, 0.075f));
        CreateBackgroundMusic(camera.gameObject);
        CreateEventSystem();

        CreateTiledSpriteObject(
            "Castle Interior Background", new Vector2(18f, 0f), new Vector2(64f, 10f),
            Color.white, castleInteriorBackgroundSprite, -20, 5f);
        CreateSpriteObject("Abyss", new Vector2(18f, -5.05f), new Vector2(64f, 2.1f),
            new Color(0.035f, 0.028f, 0.055f), pixelSprite, -19, 4f);

        CreatePlatform(
            "Starting Ground", StartingGroundCenterX, -3.65f, StartingGroundWidth, 0.9f);
        CreatePlatform("Platform 2", 8.5f, -3.65f, 4f, 0.9f);
        CreatePlatform("Platform 3", 15f, -3.65f, 6f, 0.9f);
        CreatePlatform("Platform 4", 23f, -3.65f, 7f, 0.9f);
        CreatePlatform("Platform 5", 31f, -3.65f, 7f, 0.9f);
        CreatePlatform("Finish Ground", 40.5f, -3.65f, 8f, 0.9f);

        CreateLavaPit(5f, 6.5f);
        CreateLavaPit(10.5f, 12f);
        CreateLavaPit(18f, 19.5f);
        CreateLavaPit(26.5f, 27.5f);
        CreateLavaPit(34.5f, 36.5f);

        CreatePlatform("Raised Platform 1", 9.5f, -1.75f, 2.8f, 0.38f);
        CreatePlatform("Raised Platform 2", 16.4f, -1.45f, 2.5f, 0.38f);
        CreatePlatform("Raised Platform 3", 25.8f, -1.9f, 3.2f, 0.38f);
        CreatePlatform("Raised Platform 4", 34.4f, -1.45f, 2.5f, 0.38f);
        CreatePlatform("Raised Platform 5", 40f, -1.9f, 3.2f, 0.38f);

        CreateSewerVentGroup(2.6f, SewerVentPositionY, 3);
        CreateSewerVentGroup(7.5f, SewerVentPositionY, 2);
        CreateSewerVentGroup(13.4f, SewerVentPositionY, 3);
        CreateSewerVentGroup(21.3f, SewerVentPositionY, 3);
        CreateSewerVentGroup(30.1f, SewerVentPositionY, 3);
        CreateSewerVentGroup(38f, SewerVentPositionY, 2);

        CreatePlayerAndGoal(camera);
        ConfigureCastleEntrance();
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

        AddText(topBar.transform, "Level Title", "NIVEL 1  /  CASTILLO DE LAVA",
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
            GameObject spike = CreateSpriteObject(
                $"Spike {FormatCoordinateForName(startX)}-{i + 1}", new Vector2(x, y),
                new Vector2(0.72f, 0.72f), new Color(0.68f, 0.7f, 0.76f), spikeSprite, 3);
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
        GameObject platform = CreateTiledSpriteObject(
            name, new Vector2(x, y), new Vector2(width, height), Color.white, rockTileSprite, 0);
        BoxCollider2D collider = platform.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(width, height);

        float capHeight = Mathf.Min(height, 0.18f);
        CreateTiledSpriteObject(
            $"{name} Top",
            new Vector2(x, y + height * 0.5f - capHeight * 0.5f),
            new Vector2(width, capHeight),
            Color.white,
            rockCapSprite,
            1);
    }

    private static void CreateLavaPit(float leftX, float rightX)
    {
        float width = rightX - leftX;
        Vector2 center = new Vector2((leftX + rightX) * 0.5f, -4.4f);
        GameObject lava = CreateTiledSpriteObject(
            $"Lava Pit {FormatCoordinateForName(leftX)}",
            center,
            new Vector2(width, 0.45f),
            Color.white,
            lavaSprite,
            2);
        BoxCollider2D collider = lava.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(width, 0.5f);
        lava.AddComponent<LavaHazard>();
        ConfigureLavaFlowLayer(lava);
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

    private static GameObject CreateTiledSpriteObject(
        string name,
        Vector2 position,
        Vector2 size,
        Color color,
        Sprite sprite,
        int sortingOrder,
        float z = 0f)
    {
        GameObject gameObject = new GameObject(name);
        ConfigureTiledSpriteObject(gameObject, position, size, color, sprite, sortingOrder, z);
        return gameObject;
    }

    private static void ConfigureTiledSpriteObject(
        GameObject gameObject,
        Vector2 position,
        Vector2 size,
        Color color,
        Sprite sprite,
        int sortingOrder,
        float z = 0f)
    {
        gameObject.transform.position = new Vector3(position.x, position.y, z);
        gameObject.transform.localScale = Vector3.one;
        SpriteRenderer renderer = gameObject.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = gameObject.AddComponent<SpriteRenderer>();
        }

        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = size;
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

        EditorBuildSettingsScene[] configuredScenes = scenes.ToArray();
        EditorBuildSettingsScene[] currentScenes = EditorBuildSettings.scenes;
        if (currentScenes.Length == configuredScenes.Length)
        {
            bool matches = true;
            for (int i = 0; i < currentScenes.Length; i++)
            {
                if (currentScenes[i].path != configuredScenes[i].path ||
                    currentScenes[i].enabled != configuredScenes[i].enabled)
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return;
            }
        }

        EditorBuildSettings.scenes = configuredScenes;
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

    private static bool HasDirtyScene()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.IsValid() && scene.isDirty)
            {
                return true;
            }
        }

        return false;
    }
}
