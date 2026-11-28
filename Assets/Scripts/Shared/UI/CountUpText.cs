using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class CountUpText : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private TMP_Text targetText;

    [Header("Timing (seconds)")]
    [SerializeField] private float duration = 1.2f;

    [Header("Look")]
    [SerializeField] private string format = "{0}";

    private int startValue;
    private int endValue;
    private float progress;
    private bool counting;

    public bool IsCounting => counting;

    private void OnValidate()
    {
        duration = Mathf.Max(0.05f, duration);
        if (targetText == null) targetText = GetComponent<TMP_Text>();
    }

    private void Awake()
    {
        if (targetText == null) targetText = GetComponent<TMP_Text>();
    }

    // If the object turns off mid count, it jumps to the final number so nothing waits forever.
    private void OnDisable()
    {
        if (counting) Finish();
    }

    private void Update()
    {
        if (!counting) return;

        // Clamped so a browser hiccup doesn't make the count jump.
        progress = Mathf.MoveTowards(progress, 1f, Mathf.Min(Time.unscaledDeltaTime, 0.1f) / duration);

        float eased = 1f - (1f - progress) * (1f - progress);
        Show(Mathf.RoundToInt(Mathf.Lerp(startValue, endValue, eased)));

        if (progress >= 1f) Finish();
    }

    public void Play(int from, int to)
    {
        startValue = from;
        endValue = to;
        progress = 0f;
        counting = from != to;

        Show(counting ? from : to);
    }

    private void Finish()
    {
        counting = false;
        Show(endValue);
    }

    private void Show(int value)
    {
        targetText.text = string.Format(format, value);
    }
}