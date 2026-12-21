using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlayerSpriteResourceValidator
{
    private const string LevelScenePath = "Assets/Platformer/Scenes/Level1.unity";
    private const string CastleInteriorBackgroundPath =
        "Assets/Platformer/Art/Environment/CastleInteriorBackground.png";
    private const string RockTilePath = "Assets/Platformer/Art/Environment/CastleRockTile.png";
    private const string RockCapPath = "Assets/Platformer/Art/Environment/CastleRockCap.png";
    private const string SewerGratePath = "Assets/Platformer/Art/Environment/CastleSewerGrate.png";
    private const string CastleEntranceDoorPath =
        "Assets/Platformer/Art/Environment/CastleEntranceDoor.png";
    private const int ExpectedLavaPitCount = 5;
    private const int ExpectedSewerVentCount = 16;
    private const float SewerGrateAlignmentTolerance = 0.005f;
    private const float EntranceAlignmentTolerance = 0.005f;
    // Keep the expected art offset independent from the generator's placement constant.
    private const float EntranceDoorArtworkInsetPixels = 23f;

    private static readonly string[] PlatformNames =
    {
        "Starting Ground",
        "Platform 2",
        "Platform 3",
        "Platform 4",
        "Platform 5",
        "Finish Ground",
        "Raised Platform 1",
        "Raised Platform 2",
        "Raised Platform 3",
        "Raised Platform 4",
        "Raised Platform 5"
    };

    private static readonly string[] ResourcePaths =
    {
        "PlayerSprites/GamerPlayerIdle",
        "PlayerSprites/GamerPlayerWalk_0",
        "PlayerSprites/GamerPlayerWalk_1",
        "PlayerSprites/GamerPlayerWalk_2",
        "PlayerSprites/GamerPlayerWalk_3",
        "PlayerSprites/GamerPlayerJump_0",
        "PlayerSprites/GamerPlayerJump_1",
        "PlayerSprites/GamerPlayerJump_2",
        "PlayerSprites/GamerPlayerJump_3"
    };

    public static void ValidateLevelGeneration()
    {
        PlatformerSceneGenerator.RebuildLevelSceneForAutomation();
        Validate();
    }

    public static void Validate()
    {
        foreach (string resourcePath in ResourcePaths)
        {
            if (Resources.Load<Sprite>(resourcePath) != null)
            {
                continue;
            }

            Debug.LogError($"Missing player animation sprite: Resources/{resourcePath}");
            EditorApplication.Exit(1);
            return;
        }

        if (!ValidateLevelScene())
        {
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("Validated all nine player animation sprites.");
    }

    private static bool ValidateLevelScene()
    {
        Scene levelScene = EditorSceneManager.OpenScene(LevelScenePath, OpenSceneMode.Single);
        if (!levelScene.IsValid() || !levelScene.isLoaded)
        {
            Debug.LogError($"Could not load the Level1 scene at {LevelScenePath}.");
            return false;
        }

        bool isValid = true;
        int lavaPitCount = 0;
        int sewerVentCount = 0;
        GameObject background = GameObject.Find("Castle Interior Background");
        SpriteRenderer backgroundRenderer = background == null ? null : background.GetComponent<SpriteRenderer>();
        Sprite backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CastleInteriorBackgroundPath);
        Sprite rockTileSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RockTilePath);
        Sprite rockCapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RockCapPath);
        Sprite sewerGrateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SewerGratePath);
        Sprite castleEntranceDoorSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CastleEntranceDoorPath);
        GameObject startingGround = GameObject.Find("Starting Ground");
        SpriteRenderer startingGroundRenderer =
            startingGround == null ? null : startingGround.GetComponent<SpriteRenderer>();
        if (backgroundRenderer == null ||
            backgroundRenderer.sprite == null ||
            backgroundRenderer.sprite != backgroundSprite ||
            backgroundRenderer.sortingOrder != -20 ||
            backgroundRenderer.drawMode != SpriteDrawMode.Tiled ||
            Mathf.Abs(backgroundRenderer.size.x - 64f) > 0.001f ||
            Mathf.Abs(backgroundRenderer.size.y - 10f) > 0.001f ||
            backgroundSprite == null ||
            backgroundSprite.texture.width != 2048 ||
            backgroundSprite.texture.height != 320 ||
            backgroundSprite.texture.filterMode != FilterMode.Point ||
            Mathf.Abs(backgroundSprite.pixelsPerUnit - 32f) > 0.001f ||
            Mathf.Abs(backgroundSprite.pivot.x - 1024f) > 0.001f ||
            Mathf.Abs(backgroundSprite.pivot.y - 160f) > 0.001f)
        {
            Debug.LogError("Level1 scene validation failed: the castle interior pixel-art background is missing or misconfigured.");
            isValid = false;
        }

        if (!IsImportedSpriteConfigured(
                castleEntranceDoorSprite, 128, 192, 32f, TextureWrapMode.Clamp))
        {
            Debug.LogError(
                "Level1 scene validation failed: the closed castle entrance door sprite is missing or misconfigured.");
            isValid = false;
        }

        GameObject leftSafetyWall = GameObject.Find("Left Safety Wall");
        SpriteRenderer leftSafetyWallRenderer =
            leftSafetyWall == null ? null : leftSafetyWall.GetComponent<SpriteRenderer>();
        BoxCollider2D leftSafetyWallCollider =
            leftSafetyWall == null ? null : leftSafetyWall.GetComponent<BoxCollider2D>();
        GameObject castleEntranceDoor = GameObject.Find("Castle Entrance Door");
        SpriteRenderer castleEntranceDoorRenderer =
            castleEntranceDoor == null ? null : castleEntranceDoor.GetComponent<SpriteRenderer>();
        if (leftSafetyWall == null ||
            leftSafetyWallCollider == null ||
            (leftSafetyWallRenderer != null && leftSafetyWallRenderer.enabled) ||
            castleEntranceDoorRenderer == null ||
            castleEntranceDoorRenderer.sprite != castleEntranceDoorSprite ||
            castleEntranceDoorRenderer.sortingOrder != -19 ||
            !castleEntranceDoorRenderer.bounds.Contains(leftSafetyWall.transform.position))
        {
            Debug.LogError(
                "Level1 scene validation failed: the start boundary must be invisible and covered by the closed castle entrance door.");
            isValid = false;
        }

        if (startingGroundRenderer == null)
        {
            Debug.LogError("Level1 scene validation failed: the starting ground has no SpriteRenderer.");
            isValid = false;
        }
        else if (leftSafetyWallCollider != null &&
                 startingGroundRenderer.bounds.min.x >
                 leftSafetyWallCollider.bounds.min.x + EntranceAlignmentTolerance)
        {
            Debug.LogError(
                "Level1 scene validation failed: the starting ground must extend behind the invisible left boundary.");
            isValid = false;
        }

        if (startingGroundRenderer != null &&
            castleEntranceDoorRenderer != null &&
            castleEntranceDoorSprite != null &&
            castleEntranceDoorSprite.pixelsPerUnit > 0f &&
            Mathf.Abs(
                castleEntranceDoorRenderer.bounds.min.y +
                EntranceDoorArtworkInsetPixels / castleEntranceDoorSprite.pixelsPerUnit -
                startingGroundRenderer.bounds.max.y) > EntranceAlignmentTolerance)
        {
            Debug.LogError(
                "Level1 scene validation failed: the visible castle door bottom must meet the top of the starting ground.");
            isValid = false;
        }

        if (!IsImportedSpriteConfigured(rockTileSprite, 64, 64, 64f, TextureWrapMode.Repeat))
        {
            Debug.LogError("Level1 scene validation failed: the castle floor stone sprite is missing or misconfigured.");
            isValid = false;
        }

        if (!IsImportedSpriteConfigured(rockCapSprite, 64, 16, 64f, TextureWrapMode.Repeat))
        {
            Debug.LogError("Level1 scene validation failed: the castle floor edge sprite is missing or misconfigured.");
            isValid = false;
        }

        if (!IsImportedSpriteConfigured(sewerGrateSprite, 64, 18, 64f, TextureWrapMode.Clamp))
        {
            Debug.LogError("Level1 scene validation failed: the castle sewer grate sprite is missing or misconfigured.");
            isValid = false;
        }

        foreach (string platformName in PlatformNames)
        {
            GameObject platform = GameObject.Find(platformName);
            SpriteRenderer platformRenderer = platform == null ? null : platform.GetComponent<SpriteRenderer>();
            GameObject cap = GameObject.Find($"{platformName} Top");
            SpriteRenderer capRenderer = cap == null ? null : cap.GetComponent<SpriteRenderer>();
            if (platformRenderer != null &&
                platformRenderer.sprite == rockTileSprite &&
                platformRenderer.drawMode == SpriteDrawMode.Tiled &&
                capRenderer != null &&
                capRenderer.sprite == rockCapSprite &&
                capRenderer.drawMode == SpriteDrawMode.Tiled)
            {
                continue;
            }

            Debug.LogError(
                $"Level1 scene validation failed: '{platformName}' is missing its castle stone sprites.");
            isValid = false;
        }

        foreach (GameObject root in levelScene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                GameObject gameObject = child.gameObject;
                int missingScriptCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);
                if (missingScriptCount > 0)
                {
                    Debug.LogError(
                        $"Level1 scene validation failed: '{gameObject.name}' has {missingScriptCount} missing script(s).");
                    isValid = false;
                }

                if (!gameObject.name.StartsWith("Lava Pit ", StringComparison.Ordinal))
                {
                    if (gameObject.name.StartsWith("Spike ", StringComparison.Ordinal))
                    {
                        Debug.LogError(
                            $"Level1 scene validation failed: obsolete spike '{gameObject.name}' remains.");
                        isValid = false;
                    }

                    if (!gameObject.name.StartsWith("Sewer Vent ", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    sewerVentCount++;
                    BoxCollider2D ventCollider = gameObject.GetComponent<BoxCollider2D>();
                    if (ventCollider == null || !ventCollider.isTrigger)
                    {
                        Debug.LogError(
                            $"Level1 scene validation failed: '{gameObject.name}' needs a trigger BoxCollider2D.");
                        isValid = false;
                    }

                    if (gameObject.GetComponent<SewerVentHazard>() == null)
                    {
                        Debug.LogError(
                            $"Level1 scene validation failed: '{gameObject.name}' is missing SewerVentHazard.");
                        isValid = false;
                    }

                    Transform grate = gameObject.transform.Find("Sewer Grate");
                    SpriteRenderer ventRenderer = grate == null ? null : grate.GetComponent<SpriteRenderer>();
                    if (ventRenderer == null || ventRenderer.sprite != sewerGrateSprite)
                    {
                        Debug.LogError(
                            $"Level1 scene validation failed: '{gameObject.name}' is missing the castle sewer grate sprite.");
                        isValid = false;
                    }
                    else if (startingGroundRenderer != null &&
                             Mathf.Abs(
                                 ventRenderer.bounds.max.y - startingGroundRenderer.bounds.max.y) >
                             SewerGrateAlignmentTolerance)
                    {
                        Debug.LogError(
                            $"Level1 scene validation failed: '{gameObject.name}' sewer grate top is not flush with the ground surface.");
                        isValid = false;
                    }

                    Transform smoke = gameObject.transform.Find("Smoke Puffs");
                    SpriteRenderer[] smokePuffs = smoke == null
                        ? Array.Empty<SpriteRenderer>()
                        : smoke.GetComponentsInChildren<SpriteRenderer>(true);
                    if (smokePuffs.Length != 3)
                    {
                        Debug.LogError(
                            $"Level1 scene validation failed: '{gameObject.name}' needs three rising smoke sprites.");
                        isValid = false;
                    }

                    foreach (SpriteRenderer smokePuff in smokePuffs)
                    {
                        if (smokePuff.sprite != null)
                        {
                            continue;
                        }

                        Debug.LogError(
                            $"Level1 scene validation failed: '{gameObject.name}' has a smoke puff without a sprite.");
                        isValid = false;
                    }

                    continue;
                }

                lavaPitCount++;
                BoxCollider2D collider = gameObject.GetComponent<BoxCollider2D>();
                if (collider == null || !collider.isTrigger)
                {
                    Debug.LogError(
                        $"Level1 scene validation failed: '{gameObject.name}' needs a trigger BoxCollider2D.");
                    isValid = false;
                }

                if (gameObject.GetComponent<LavaHazard>() == null)
                {
                    Debug.LogError(
                        $"Level1 scene validation failed: '{gameObject.name}' is missing LavaHazard.");
                    isValid = false;
                }

                SpriteRenderer renderer = gameObject.GetComponent<SpriteRenderer>();
                if (renderer == null || renderer.sprite == null)
                {
                    Debug.LogError(
                        $"Level1 scene validation failed: '{gameObject.name}' is missing its sprite.");
                    isValid = false;
                }

                Transform flow = gameObject.transform.Find("Lava Flow");
                SpriteRenderer flowRenderer = flow == null ? null : flow.GetComponent<SpriteRenderer>();
                if (flowRenderer == null || flowRenderer.sprite == null)
                {
                    Debug.LogError(
                        $"Level1 scene validation failed: '{gameObject.name}' is missing its animated lava layer.");
                    isValid = false;
                }
            }
        }

        if (lavaPitCount != ExpectedLavaPitCount)
        {
            Debug.LogError(
                $"Level1 scene validation failed: expected {ExpectedLavaPitCount} lava pits, found {lavaPitCount}.");
            isValid = false;
        }

        if (sewerVentCount != ExpectedSewerVentCount)
        {
            Debug.LogError(
                $"Level1 scene validation failed: expected {ExpectedSewerVentCount} sewer vents, found {sewerVentCount}.");
            isValid = false;
        }

        if (isValid)
        {
            Debug.Log(
                "Validated Level1 castle entrance, background, floor, aligned sewer-grate sprites, five moving lava hazards, and 16 smoking sewer vents.");
        }

        return isValid;
    }

    private static bool IsImportedSpriteConfigured(
        Sprite sprite,
        int width,
        int height,
        float pixelsPerUnit,
        TextureWrapMode wrapMode)
    {
        if (sprite == null || sprite.texture == null)
        {
            return false;
        }

        Texture2D texture = sprite.texture;
        return texture.width == width &&
               texture.height == height &&
               texture.filterMode == FilterMode.Point &&
               texture.wrapMode == wrapMode &&
               Mathf.Abs(sprite.pixelsPerUnit - pixelsPerUnit) <= 0.001f &&
               Mathf.Abs(sprite.pivot.x - width * 0.5f) <= 0.001f &&
               Mathf.Abs(sprite.pivot.y - height * 0.5f) <= 0.001f &&
               sprite.vertices.Length == 4;
    }
}
