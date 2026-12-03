using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Slider slider;

    [Header("Percent (optional)")]
    [SerializeField] private TMP_Text percentText1;
    [SerializeField] private TMP_Text percentText2;

    [Header("Channel")]
    [SerializeField] private SettingsData.Channel channel = SettingsData.Channel.Master;

    private void OnValidate()
    {
        if (slider == null) slider = GetComponent<Slider>();
    }

    private void Awake()
    {
        if (slider == null) slider = GetComponent<Slider>();

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

    // Every time the panel opens the slider shows the volume in use.
    private void OnEnable()
    {
        float value = SettingsData.GetVolume(channel);
        slider.SetValueWithoutNotify(value);
        ShowPercent(value);
    }

    private void Start()
    {
        slider.onValueChanged.AddListener(OnValueChanged);
        SettingsData.VolumeChanged += OnVolumeChanged;
    }

    private void OnDestroy()
    {
        slider.onValueChanged.RemoveListener(OnValueChanged);
        SettingsData.VolumeChanged -= OnVolumeChanged;
    }

    private void OnValueChanged(float value)
    {
        SettingsData.SetVolume(channel, value);
        ShowPercent(value);
    }

    // Discarding a change moves the slider back to the saved volume.
    private void OnVolumeChanged(SettingsData.Channel changed, float value)
    {
        if (changed != channel) return;

        slider.SetValueWithoutNotify(value);
        ShowPercent(value);
    }

    private void ShowPercent(float value)
    {
        string text = Mathf.RoundToInt(value * 100f) + "%";
        if (percentText1 != null) percentText1.text = text;
        if (percentText2 != null) percentText2.text = text;
    }
}