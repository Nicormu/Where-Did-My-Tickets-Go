using UnityEngine;

// A background that several panels share. It stays up while any of them is open,
// so swapping one panel for another only changes what's on top.
[RequireComponent(typeof(CanvasGroup))]
public class SharedBackground : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private CanvasGroup group;

    [Header("Panels")]
    [SerializeField] private PanelFade[] panels;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeTime = 0.25f;

    private void OnValidate()
    {
        fadeTime = Mathf.Max(0.01f, fadeTime);
        if (group == null) group = GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        // Starts where it should be, without fading.
        bool open = AnyOpen();
        group.alpha = open ? 1f : 0f;
        group.blocksRaycasts = open;
    }

    private void Update()
    {
        float target = AnyOpen() ? 1f : 0f;
        group.blocksRaycasts = target > 0f;

        if (Mathf.Approximately(group.alpha, target)) return;

        // Clamped so a browser hiccup doesn't make the fade jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        group.alpha = Mathf.MoveTowards(group.alpha, target, dt / fadeTime);
    }

    // A panel that is fading out already counts as gone, so the background leaves with it.
    private bool AnyOpen()
    {
        if (panels == null) return false;

        foreach (PanelFade panel in panels)
        {
            if (panel != null && panel.gameObject.activeInHierarchy && !panel.IsClosing) return true;
        }

        return false;
    }
}