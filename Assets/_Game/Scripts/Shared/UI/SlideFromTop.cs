using System;
using UnityEngine;

// Slides a UI element down from above the screen and back up. Where it sits in the scene
// is where it stops. Whoever uses it has to activate the object first.
public class SlideFromTop : MonoBehaviour
{
    [Header("Timing (seconds)")]
    [SerializeField] private float slideTime = 0.35f;

    private RectTransform rect;
    private Vector2 restPosition;
    private float offset;
    private float progress;
    private float target;
    private Action onDone;

    public bool IsMoving => !Mathf.Approximately(progress, target);

    private void OnValidate()
    {
        slideTime = Mathf.Max(0.01f, slideTime);
    }

    private void Awake()
    {
        Cache();
    }

    private void Update()
    {
        if (!IsMoving) return;

        // Clamped so a browser hiccup doesn't make the slide jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        progress = Mathf.MoveTowards(progress, target, dt / slideTime);
        Apply();

        if (IsMoving) return;

        // Cleared before calling, the callback may start another slide.
        Action done = onDone;
        onDone = null;
        done?.Invoke();
    }

    // Always starts from above the screen.
    public void In()
    {
        Cache();
        Measure();

        progress = 0f;
        target = 1f;
        onDone = null;
        Apply();
    }

    public void Out(Action done = null)
    {
        Cache();
        Measure();

        target = 0f;
        onDone = done;
        Apply();

        if (IsMoving) return;

        onDone = null;
        done?.Invoke();
    }

    private void Cache()
    {
        if (rect != null) return;

        rect = (RectTransform)transform;
        restPosition = rect.anchoredPosition;
    }

    // How far up it has to go so nothing of it, children included, is left on screen.
    private void Measure()
    {
        rect.anchoredPosition = restPosition;

        RectTransform canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas, rect);
        float distance = Mathf.Max(0f, canvas.rect.yMax - bounds.min.y);

        Vector3 world = canvas.TransformVector(new Vector3(0f, distance, 0f));
        offset = rect.parent.InverseTransformVector(world).y;
    }

    private void Apply()
    {
        float eased = Mathf.SmoothStep(0f, 1f, progress);
        rect.anchoredPosition = restPosition + new Vector2(0f, offset * (1f - eased));
    }
}