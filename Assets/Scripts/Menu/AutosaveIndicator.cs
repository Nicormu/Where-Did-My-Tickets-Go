using UnityEngine;

public class AutosaveIndicator : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private GameObject indicator;
    [SerializeField] private GameObject image;

    [Header("Timing (seconds)")]
    [SerializeField] private float showTime = 1.5f;

    private float timer;

    private void OnValidate()
    {
        showTime = Mathf.Max(0.1f, showTime);
    }

    private void Start()
    {
        if (image != null) image.SetActive(false);
        if (indicator != null) indicator.SetActive(false);
        SaveData.Saved += OnSaved;
    }

    private void OnDestroy()
    {
        SaveData.Saved -= OnSaved;
    }

    private void Update()
    {
        if (timer <= 0f) return;

        timer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (timer <= 0f)
        {
            if (image != null) image.SetActive(false);
            if (indicator != null) indicator.SetActive(false);
        }
    }

    private void OnSaved()
    {
        timer = showTime;
        if (indicator != null) indicator.SetActive(true);
        if (image != null) image.SetActive(true);
    }
}