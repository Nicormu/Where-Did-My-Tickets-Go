using UnityEngine;
using TMPro;

// Goes on the tickets or wallet text. It pulses when there isn't enough to buy something.
[RequireComponent(typeof(TMP_Text))]
public class NoFundsPulse : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private TMP_Text targetText;

    [Header("Timing (seconds)")]
    [SerializeField] private float duration = 1.5f;
    [SerializeField] private float pulseTime = 0.5f;

    [Header("Look")]
    [SerializeField] private float pulseScale = 1.3f;
    [SerializeField] private Color alertColor = Color.red;
    [SerializeField] private Color flashColor = Color.white;

    private Vector3 baseScale;
    private Color baseColor;
    private float timer;
    private float totalTime;
    private bool playing;

    private void OnValidate()
    {
        duration = Mathf.Max(0.1f, duration);
        pulseTime = Mathf.Max(0.1f, pulseTime);
        pulseScale = Mathf.Max(1f, pulseScale);
        if (targetText == null) targetText = GetComponent<TMP_Text>();
    }

    private void Awake()
    {
        if (targetText == null) targetText = GetComponent<TMP_Text>();
    }

    private void OnDisable()
    {
        Stop();
    }

    private void Update()
    {
        if (!playing) return;

        // Clamped so a browser hiccup doesn't make the pulse jump.
        timer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (timer >= totalTime)
        {
            Stop();
            return;
        }

        Apply();
    }

    public void Play()
    {
        // Pressing again starts over, without taking the pulsed look as the normal one.
        if (!playing)
        {
            baseScale = targetText.rectTransform.localScale;
            baseColor = targetText.color;
        }

        // Whole pulses only, so it always ends at its normal size.
        totalTime = Mathf.Max(1, Mathf.RoundToInt(duration / pulseTime)) * pulseTime;
        timer = 0f;
        playing = true;
        Apply();
    }

    private void Apply()
    {
        float wave = 0.5f - 0.5f * Mathf.Cos(timer / pulseTime * Mathf.PI * 2f);

        targetText.rectTransform.localScale = baseScale * Mathf.Lerp(1f, pulseScale, wave);

        Color color = Color.Lerp(flashColor, alertColor, wave);
        color.a = baseColor.a;
        targetText.color = color;
    }

    private void Stop()
    {
        if (!playing) return;

        playing = false;
        targetText.rectTransform.localScale = baseScale;
        targetText.color = baseColor;
    }
}