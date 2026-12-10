using UnityEngine;
using UnityEngine.Audio;

public class AudioVolumes : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private AudioMixer mixer;

    [Header("Exposed parameters")]
    [SerializeField] private string masterParameter = "MasterVolume";
    [SerializeField] private string musicParameter = "MusicVolume";
    [SerializeField] private string sfxParameter = "SFXVolume";

    private const float MinDecibels = -80f;

    private static AudioVolumes instance;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        Apply(SettingsData.Channel.Master, SettingsData.GetVolume(SettingsData.Channel.Master));
        Apply(SettingsData.Channel.Music, SettingsData.GetVolume(SettingsData.Channel.Music));
        Apply(SettingsData.Channel.SFX, SettingsData.GetVolume(SettingsData.Channel.SFX));

        SettingsData.VolumeChanged += Apply;
    }

    private void OnDestroy()
    {
        SettingsData.VolumeChanged -= Apply;
        if (instance == this) instance = null;
    }

    // Cuts only the music, the effects keep playing. It comes back when the next scene applies the saved volumes in Start.
    public static void SilenceMusic()
    {
        MusicPlayer.StopAll();
        if (instance != null) instance.MuteMusic();
    }

    private void MuteMusic()
    {
        if (mixer == null) return;

        mixer.SetFloat(musicParameter, MinDecibels);
    }

    private void Apply(SettingsData.Channel channel, float volume)
    {
        if (mixer == null) return;

        // The mixer works in decibels, so the 0 to 1 value goes through a log curve.
        float decibels = volume <= 0.0001f ? MinDecibels : Mathf.Log10(volume) * 20f;
        mixer.SetFloat(ParameterFor(channel), decibels);
    }

    private string ParameterFor(SettingsData.Channel channel)
    {
        switch (channel)
        {
            case SettingsData.Channel.Master: return masterParameter;
            case SettingsData.Channel.Music: return musicParameter;
            default: return sfxParameter;
        }
    }
}