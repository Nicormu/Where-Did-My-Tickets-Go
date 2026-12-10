using UnityEngine;

// Shakes a button sideways. It runs before everything else so it can take its offset back
// before other scripts, like UIHoverEffect, move the button.
[DefaultExecutionOrder(-2000)]
public class UIShake : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private RectTransform targetTransform;

    [Header("Timing (seconds)")]
    [SerializeField] private float duration = 0.35f;

    [Header("Movement")]
    [SerializeField] private float strength = 12f;
    [SerializeField] private float shakesPerSecond = 18f;

    private Vector2 offset;
    private float timer;
    private bool shaking;

    private void OnValidate()
    {
        duration = Mathf.Max(0.05f, duration);
        strength = Mathf.Max(0f, strength);
        shakesPerSecond = Mathf.Max(1f, shakesPerSecond);
        if (targetTransform == null) targetTransform = GetComponent<RectTransform>();
    }

    private void Awake()
    {
        if (targetTransform == null) targetTransform = GetComponent<RectTransform>();
    }

    private void OnDisable()
    {
        shaking = false;
        RemoveOffset();
    }

    private void Update()
    {
        RemoveOffset();
    }

    private void LateUpdate()
    {
        if (!shaking) return;

        // Clamped so a browser hiccup doesn't skip the whole shake.
        timer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (timer >= duration)
        {
            shaking = false;
            return;
        }

        float fade = 1f - timer / duration;
        float wave = Mathf.Sin(timer * shakesPerSecond * Mathf.PI * 2f);

        offset = new Vector2(wave * strength * fade, 0f);
        targetTransform.anchoredPosition += offset;
    }

    public void Play()
    {
        timer = 0f;
        shaking = true;
    }

    // Does nothing if the object doesn't have a UIShake.
    public static void PlayOn(Component target)
    {
        if (target != null && target.TryGetComponent(out UIShake shake)) shake.Play();
    }

    private void RemoveOffset()
    {
        if (offset == Vector2.zero) return;

        targetTransform.anchoredPosition -= offset;
        offset = Vector2.zero;
    }
}