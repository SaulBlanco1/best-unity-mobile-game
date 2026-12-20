using UnityEngine;

public static class GameProgress
{
    private const string VolumePreference = "simple_platformer.volume";
    private const string HighestUnlockedLevelPreference = "simple_platformer.highest_unlocked_level";
    private const string LastCompletedLevelPreference = "simple_platformer.last_completed_level";

    public static int VolumePercent => PlayerPrefs.GetInt(VolumePreference, 100);

    public static int LastCompletedLevel => PlayerPrefs.GetInt(LastCompletedLevelPreference, 0);

    public static void SetVolumePercent(float percent)
    {
        int clampedPercent = Mathf.RoundToInt(Mathf.Clamp(percent, 0f, 100f));
        PlayerPrefs.SetInt(VolumePreference, clampedPercent);
        AudioListener.volume = clampedPercent / 100f;
    }

    public static void ApplySavedVolume()
    {
        AudioListener.volume = VolumePercent / 100f;
    }

    public static void CompleteLevel(int level)
    {
        if (level < 1)
        {
            return;
        }

        PlayerPrefs.SetInt($"simple_platformer.level_{level}_completed", 1);
        PlayerPrefs.SetInt(LastCompletedLevelPreference, level);

        int highestUnlockedLevel = PlayerPrefs.GetInt(HighestUnlockedLevelPreference, 1);
        PlayerPrefs.SetInt(HighestUnlockedLevelPreference, Mathf.Max(highestUnlockedLevel, level + 1));
        PlayerPrefs.Save();
    }

    public static bool HasCompletedLevel(int level)
    {
        return PlayerPrefs.GetInt($"simple_platformer.level_{level}_completed", 0) == 1;
    }
}
