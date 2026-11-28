using UnityEngine;

// Values stay in memory until the next PlayerPrefs.Save (the Save button or any autosave).
public static class SettingsData
{
    public enum Channel { Master, Music, SFX }

    private const string VolumeKey = "volume_";
    private const string LanguageKey = "language";
    private const float DefaultVolume = 0.8f;

    // Fires when a volume changes, so the mixer can follow.
    public static event System.Action<Channel, float> VolumeChanged;

    public static string LanguageCode => PlayerPrefs.GetString(LanguageKey, "en");

    public static float GetVolume(Channel channel)
    {
        return PlayerPrefs.GetFloat(VolumeKey + channel, DefaultVolume);
    }

    public static void SetVolume(Channel channel, float value)
    {
        value = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumeKey + channel, value);
        if (VolumeChanged != null) VolumeChanged(channel, value);
    }

    public static void SetLanguageCode(string code)
    {
        PlayerPrefs.SetString(LanguageKey, code);
    }
}