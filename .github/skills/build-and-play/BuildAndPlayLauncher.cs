using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildAndPlayLauncher
{
    private const string LevelPath = "Assets/Platformer/Scenes/Level1.unity";
    // This copied launcher must validate develop before the project-side validator is available there.
    private static readonly string[] PlayerSpriteResources =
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

    public static void ValidatePlayerSprites()
    {
        foreach (string resourcePath in PlayerSpriteResources)
        {
            if (Resources.Load<Sprite>(resourcePath) != null)
            {
                continue;
            }

            Debug.LogError($"Missing player animation sprite: Resources/{resourcePath}");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("Validated all nine player animation sprites.");
    }

    public static void OpenLevelAndPlay()
    {
        string sceneFilePath = Path.Combine(Application.dataPath, "Platformer/Scenes/Level1.unity");
        if (!File.Exists(sceneFilePath))
        {
            Debug.LogError($"Could not find the platformer test scene at {sceneFilePath}.");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(LevelPath, OpenSceneMode.Single);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError($"Could not open the platformer test scene at {LevelPath}.");
            return;
        }

        Debug.Log($"Opened {LevelPath}; entering Play Mode.");
        EditorApplication.delayCall += EnterPlayMode;
    }

    private static void EnterPlayMode()
    {
        EditorApplication.playModeStateChanged -= ConfirmPlayModeEntered;
        EditorApplication.playModeStateChanged += ConfirmPlayModeEntered;
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = true;
        }
    }

    private static void ConfirmPlayModeEntered(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode)
        {
            return;
        }

        EditorApplication.playModeStateChanged -= ConfirmPlayModeEntered;
        Debug.Log("BuildAndPlay entered Play Mode.");
    }
}
