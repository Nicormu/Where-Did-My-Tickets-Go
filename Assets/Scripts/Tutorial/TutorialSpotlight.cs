using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class TutorialSpotlight : MonoBehaviour, ICanvasRaycastFilter
{
    [Header("Pieces")]
    [SerializeField] private Image image;
    [SerializeField] private Material spotlightMaterial;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeTime = 0.3f;

    [Header("Look")]
    [SerializeField] private Color dimColor = new Color(0f, 0f, 0f, 0.85f);
    [SerializeField] private Vector2 padding = new Vector2(12f, 12f);
    [SerializeField] private float cornerRadius = 12f;
    [SerializeField] private float softness = 2f;
    [SerializeField] private float glowWidth = 40f;
    [SerializeField] private float pulseSpeed = 4f;
    [SerializeField] private Color glowColor = new Color(1f, 0.9f, 0.4f, 0.9f);

    private static readonly int HoleId = Shader.PropertyToID("_Hole");
    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int CornerId = Shader.PropertyToID("_Corner");
    private static readonly int SoftId = Shader.PropertyToID("_Soft");
    private static readonly int GlowWidthId = Shader.PropertyToID("_GlowWidth");
    private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
    private static readonly int PulseId = Shader.PropertyToID("_Pulse");
    private static readonly int FadeId = Shader.PropertyToID("_Fade");

    private readonly Vector3[] corners = new Vector3[4];

    private bool initialized;
    private Material instance;
    private RectTransform rect;
    private RectTransform target;
    private bool clicksThrough;
    private Vector2 holeCenter;
    private Vector2 holeHalf;
    private float pulseTime;
    private float fade;
    private float fadeTarget;
    private bool closing;

    public RectTransform Target => target;

    private void OnValidate()
    {
        fadeTime = Mathf.Max(0.01f, fadeTime);
        padding.x = Mathf.Max(0f, padding.x);
        padding.y = Mathf.Max(0f, padding.y);
        cornerRadius = Mathf.Max(0f, cornerRadius);
        softness = Mathf.Max(0.01f, softness);
        glowWidth = Mathf.Max(0.01f, glowWidth);
        pulseSpeed = Mathf.Max(0f, pulseSpeed);
        if (image == null) image = GetComponent<Image>();
        if (image != null) image.color = dimColor;
    }

    private void Awake()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        if (image == null) image = GetComponent<Image>();
        image.color = dimColor;

        rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        image.raycastTarget = true;

        if (spotlightMaterial != null)
        {
            instance = new Material(spotlightMaterial);
            image.material = instance;
        }
        else
        {
            image.material = null;
        }
    }

    private void OnDestroy()
    {
        if (instance != null) Destroy(instance);
    }

    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        pulseTime += dt;
        fade = Mathf.MoveTowards(fade, fadeTarget, dt / fadeTime);
        Apply();

        if (closing && fade <= 0f) Close();
    }

    public void Show(RectTransform newTarget, bool letClicksThrough)
    {
        EnsureInitialized();

        target = newTarget;
        clicksThrough = letClicksThrough;
        closing = false;
        fadeTarget = 1f;

        if (!gameObject.activeSelf)
        {
            fade = 0f;
            pulseTime = 0f;
            gameObject.SetActive(true);
        }

        Apply();
    }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;

        closing = true;
        fadeTarget = 0f;
        if (fade <= 0f) Close();
    }

    private void Close()
    {
        closing = false;
        target = null;
        gameObject.SetActive(false);
    }

    public bool TryGetTargetNormalizedY(out float normalizedY)
    {
        if (target == null || rect == null)
        {
            normalizedY = 0.5f;
            return false;
        }

        Rect area = rect.rect;
        if (area.height <= 0.001f)
        {
            normalizedY = 0.5f;
            return false;
        }

        normalizedY = (holeCenter.y - area.yMin) / area.height;
        return true;
    }

    private void Apply()
    {
        if (target != null && target.gameObject.activeInHierarchy)
        {
            target.GetWorldCorners(corners);
            Vector2 min = rect.InverseTransformPoint(corners[0]);
            Vector2 max = min;

            for (int i = 1; i < 4; i++)
            {
                Vector2 point = rect.InverseTransformPoint(corners[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            holeCenter = (min + max) * 0.5f;
            holeHalf = (max - min) * 0.5f + padding;
        }
        else
        {
            holeCenter = new Vector2(-100000f, -100000f);
            holeHalf = Vector2.zero;
        }

        if (instance == null)
        {
            Color c = dimColor;
            c.a *= fade;
            image.color = c;
            return;
        }

        image.color = dimColor;

        Rect area = rect.rect;
        Vector2 shaderCenter = holeCenter - area.min;
        float corner = Mathf.Min(cornerRadius, holeHalf.x, holeHalf.y);
        float pulse = 0.75f + 0.25f * Mathf.Sin(pulseTime * pulseSpeed);

        instance.SetVector(HoleId, new Vector4(shaderCenter.x, shaderCenter.y, holeHalf.x, holeHalf.y));
        instance.SetVector(SizeId, new Vector4(area.width, area.height, 0f, 0f));
        instance.SetFloat(CornerId, corner);
        instance.SetFloat(SoftId, softness);
        instance.SetFloat(GlowWidthId, glowWidth);
        instance.SetColor(GlowColorId, glowColor);
        instance.SetFloat(PulseId, pulse);
        instance.SetFloat(FadeId, fade);
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (closing) return false;
        if (!clicksThrough || target == null) return true;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, eventCamera, out Vector2 local)) return true;

        bool insideHole = Mathf.Abs(local.x - holeCenter.x) <= holeHalf.x
            && Mathf.Abs(local.y - holeCenter.y) <= holeHalf.y;

        return !insideHole;
    }
}