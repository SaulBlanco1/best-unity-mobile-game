using UnityEditor;
using UnityEngine;

public static class PlayerSpriteResourceValidator
{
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

        Debug.Log("Validated all nine player animation sprites.");
    }
}
