using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CopilotUnityDevelopPlaytestLauncher
{
    private const string LevelPath = "Assets/Platformer/Scenes/Level1.unity";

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
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = true;
        }
    }
}
