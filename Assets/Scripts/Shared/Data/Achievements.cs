using UnityEngine;

// What the player has unlocked. It lives in PlayerPrefs, so the data reset clears it too.
public static class Achievements
{
    private const string UnlockedKey = "achievement_";

    // Fires once, the first time an achievement is unlocked.
    public static event System.Action<AchievementData> Unlocked;

    public static bool IsUnlocked(AchievementData achievement)
    {
        return PlayerPrefs.GetInt(UnlockedKey + achievement.Id, 0) == 1;
    }

    // Returns true only if it was locked before.
    public static bool Unlock(AchievementData achievement)
    {
        if (achievement == null || IsUnlocked(achievement)) return false;

        PlayerPrefs.SetInt(UnlockedKey + achievement.Id, 1);
        SaveData.SaveNow();
        Unlocked?.Invoke(achievement);
        return true;
    }
}