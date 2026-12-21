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
    private const int ExpectedLavaPitCount = 5;
    private const int ExpectedSewerVentCount = 16;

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
                    if (ventRenderer == null || ventRenderer.sprite == null)
                    {
                        Debug.LogError(
                            $"Level1 scene validation failed: '{gameObject.name}' is missing its grate sprite.");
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
            Debug.Log("Validated Level1 castle interior background, five moving lava hazards, and 16 smoking sewer vents.");
        }

        return isValid;
    }
}
