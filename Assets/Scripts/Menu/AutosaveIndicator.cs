using UnityEngine;

public class AutosaveIndicator : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private GameObject indicator;

    [Header("Timing (seconds)")]
    [SerializeField] private float showTime = 1.5f;

    private float timer;

    private void OnValidate()
    {
        showTime = Mathf.Max(0.1f, showTime);
    }

    private void Start()
    {
        indicator.SetActive(false);
        SaveData.Saved += OnSaved;
    }

    private void OnDestroy()
    {
        SaveData.Saved -= OnSaved;
    }

    private void Update()
    {
        if (!indicator.activeSelf) return;

        timer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (timer <= 0f) indicator.SetActive(false);
    }

    private void OnSaved()
    {
        timer = showTime;
        indicator.SetActive(true);
    }
}