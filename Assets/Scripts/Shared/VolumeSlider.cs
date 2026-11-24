using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Slider slider;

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

    // Every time the panel opens the slider shows the saved value.
    private void OnEnable()
    {
        slider.SetValueWithoutNotify(SettingsData.GetVolume(channel));
    }

    private void Start()
    {
        slider.onValueChanged.AddListener(OnValueChanged);
    }

    private void OnDestroy()
    {
        slider.onValueChanged.RemoveListener(OnValueChanged);
    }

    private void OnValueChanged(float value)
    {
        SettingsData.SetVolume(channel, value);
    }
}