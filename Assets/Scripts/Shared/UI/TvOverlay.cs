using UnityEngine;
using UnityEngine.UI;

// A layer over the whole screen that gives it the look of an old TV: moving lines, a rolling band,
// darker edges and a rounded frame. Put it as the last child of the canvas, and clicks go through it.
// The Image color is the overall opacity.
[RequireComponent(typeof(Image))]
public class TvOverlay : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Image image;
    [SerializeField] private Material tvMaterial;

    [Header("Frame")]
    [SerializeField] private float inset = 0f;
    [SerializeField] private float cornerRadius = 60f;
    [SerializeField] private float edgeSoftness = 1.5f;
    [SerializeField] private float edgeShadowWidth = 120f;
    [SerializeField, Range(0f, 1f)] private float edgeShadowStrength = 0.6f;
    [SerializeField] private Color bezelColor = Color.black;

    [Header("Lines")]
    [SerializeField] private float lineSpacing = 4f;
    [SerializeField, Range(0f, 1f)] private float lineStrength = 0.15f;
    [SerializeField] private float lineScrollSpeed = 20f;

    [Header("Rolling band")]
    [SerializeField] private float bandHeight = 250f;
    [SerializeField, Range(0f, 1f)] private float bandStrength = 0.06f;
    [SerializeField] private float bandSpeed = 120f;

    [Header("Flicker")]
    [SerializeField, Range(0f, 1f)] private float flicker = 0.03f;

    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int TimeId = Shader.PropertyToID("_TvTime");
    private static readonly int InsetId = Shader.PropertyToID("_Inset");
    private static readonly int CornerId = Shader.PropertyToID("_Corner");
    private static readonly int SoftId = Shader.PropertyToID("_Soft");
    private static readonly int EdgeWidthId = Shader.PropertyToID("_EdgeWidth");
    private static readonly int EdgeStrengthId = Shader.PropertyToID("_EdgeStrength");
    private static readonly int BezelColorId = Shader.PropertyToID("_BezelColor");
    private static readonly int LineSpacingId = Shader.PropertyToID("_LineSpacing");
    private static readonly int LineStrengthId = Shader.PropertyToID("_LineStrength");
    private static readonly int LineScrollId = Shader.PropertyToID("_LineScroll");
    private static readonly int BandHeightId = Shader.PropertyToID("_BandHeight");
    private static readonly int BandStrengthId = Shader.PropertyToID("_BandStrength");
    private static readonly int BandSpeedId = Shader.PropertyToID("_BandSpeed");
    private static readonly int FlickerId = Shader.PropertyToID("_Flicker");

    private Material instance;
    private RectTransform rect;
    private float tvTime;

    private void OnValidate()
    {
        inset = Mathf.Max(0f, inset);
        cornerRadius = Mathf.Max(0f, cornerRadius);
        edgeSoftness = Mathf.Max(0.01f, edgeSoftness);
        edgeShadowWidth = Mathf.Max(0.01f, edgeShadowWidth);
        lineSpacing = Mathf.Max(0.5f, lineSpacing);
        bandHeight = Mathf.Max(1f, bandHeight);
        if (image == null) image = GetComponent<Image>();
    }

    private void Awake()
    {
        if (image == null) image = GetComponent<Image>();

        // Fills the whole canvas and never blocks a click.
        rect = (RectTransform)transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        image.raycastTarget = false;

        if (tvMaterial == null)
        {
            Debug.LogWarning("TvOverlay: assign the TV material.");
            enabled = false;
            return;
        }

        instance = new Material(tvMaterial);
        image.material = instance;
        Apply();
    }

    private void OnDestroy()
    {
        if (instance != null) Destroy(instance);
    }

    private void Update()
    {
        // Clamped so a browser hiccup doesn't make the lines jump.
        tvTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        Apply();
    }

    private void Apply()
    {
        Rect area = rect.rect;

        instance.SetVector(SizeId, new Vector4(area.width, area.height, 0f, 0f));
        instance.SetFloat(TimeId, tvTime);
        instance.SetFloat(InsetId, inset);
        instance.SetFloat(CornerId, cornerRadius);
        instance.SetFloat(SoftId, edgeSoftness);
        instance.SetFloat(EdgeWidthId, edgeShadowWidth);
        instance.SetFloat(EdgeStrengthId, edgeShadowStrength);
        instance.SetColor(BezelColorId, bezelColor);
        instance.SetFloat(LineSpacingId, lineSpacing);
        instance.SetFloat(LineStrengthId, lineStrength);
        instance.SetFloat(LineScrollId, lineScrollSpeed);
        instance.SetFloat(BandHeightId, bandHeight);
        instance.SetFloat(BandStrengthId, bandStrength);
        instance.SetFloat(BandSpeedId, bandSpeed);
        instance.SetFloat(FlickerId, flicker);
    }
}