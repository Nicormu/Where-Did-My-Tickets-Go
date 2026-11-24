using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class PanelFade : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private CanvasGroup group;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeTime = 0.25f;

    private bool fadingIn;
    private bool fadingOut;
    private System.Action onClosed;

    public bool IsClosing => fadingOut;

    private void OnValidate()
    {
        fadeTime = Mathf.Max(0.01f, fadeTime);
        if (group == null) group = GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        group.alpha = 0f;
        group.interactable = true;
        fadingIn = true;
        fadingOut = false;
    }

    private void OnDisable()
    {
        fadingIn = false;
        fadingOut = false;
        onClosed = null;
        group.alpha = 1f;
        group.interactable = true;
    }

    private void Update()
    {
        if (!fadingIn && !fadingOut) return;

        // Clamped so a browser hiccup doesn't make the fade jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        float target = fadingOut ? 0f : 1f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, dt / fadeTime);

        if (!Mathf.Approximately(group.alpha, target)) return;

        if (fadingIn)
        {
            fadingIn = false;
        }
        else
        {
            FinishClose();
        }
    }

    // Fades out, turns the panel off and then calls back.
    public void FadeOut(System.Action onFinished = null)
    {
        if (fadingOut) return;

        if (!gameObject.activeInHierarchy)
        {
            if (onFinished != null) onFinished();
            return;
        }

        fadingIn = false;
        fadingOut = true;
        onClosed = onFinished;
        group.interactable = false;
    }

    private void FinishClose()
    {
        System.Action callback = onClosed;
        gameObject.SetActive(false);
        if (callback != null) callback();
    }
}