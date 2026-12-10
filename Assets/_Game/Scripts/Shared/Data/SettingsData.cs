using System.Collections.Generic;
using UnityEngine;

// Saved volumes sit in PlayerPrefs. A change from the settings panel is only pending:
// the mixer follows it, but nothing is stored until ApplyVolumes.
public static class SettingsData
{
    public enum Channel { Master, Music, SFX }

    private const string VolumeKey = "volume_";
    private const string LanguageKey = "language";
    private const float DefaultVolume = 0.8f;

    private static readonly Dictionary<Channel, float> pending = new Dictionary<Channel, float>();

    // Fires when a volume changes, so the mixer can follow.
    public static event System.Action<Channel, float> VolumeChanged;

    // Fires when a volume change becomes pending, is applied or is discarded.
    public static event System.Action PendingChanged;

    public static string LanguageCode => PlayerPrefs.GetString(LanguageKey, "en");

    public static bool HasPendingVolume => pending.Count > 0;

    // What is playing right now: the pending value if there is one, the saved one if not.
    public static float GetVolume(Channel channel)
    {
        return pending.TryGetValue(channel, out float value) ? value : GetSavedVolume(channel);
    }

    private static float GetSavedVolume(Channel channel)
    {
        return PlayerPrefs.GetFloat(VolumeKey + channel, DefaultVolume);
    }

    public static void SetVolume(Channel channel, float value)
    {
        value = Mathf.Clamp01(value);

        if (Mathf.Approximately(value, GetSavedVolume(channel))) pending.Remove(channel);
        else pending[channel] = value;

        VolumeChanged?.Invoke(channel, value);
        PendingChanged?.Invoke();
    }

    // Stores what was pending. The caller saves with SaveData.SaveNow.
    public static void ApplyVolumes()
    {
        if (pending.Count == 0) return;

        foreach (KeyValuePair<Channel, float> pair in pending)
        {
            PlayerPrefs.SetFloat(VolumeKey + pair.Key, pair.Value);
        }

        pending.Clear();
        PendingChanged?.Invoke();
    }

    // Goes back to the saved volumes.
    public static void DiscardVolumes()
    {
        if (pending.Count == 0) return;

        List<Channel> channels = new List<Channel>(pending.Keys);
        pending.Clear();

        foreach (Channel channel in channels)
        {
            VolumeChanged?.Invoke(channel, GetSavedVolume(channel));
        }

        PendingChanged?.Invoke();
    }

    public static void SetLanguageCode(string code)
    {
        PlayerPrefs.SetString(LanguageKey, code);
    }
}