using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlayerSpriteResourceValidator
{
    private const string LevelScenePath = "Assets/Platformer/Scenes/Level1.unity";
    private const int ExpectedLavaPitCount = 5;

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
            }
        }

        if (lavaPitCount != ExpectedLavaPitCount)
        {
            Debug.LogError(
                $"Level1 scene validation failed: expected {ExpectedLavaPitCount} lava pits, found {lavaPitCount}.");
            isValid = false;
        }

        if (isValid)
        {
            Debug.Log("Validated Level1 scene references and five lava hazards.");
        }

        return isValid;
    }
}
