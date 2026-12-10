using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Sprites;

[RequireComponent(typeof(Image))]
public class SkinSlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Pieces")]
    [SerializeField] private Image targetImage;
    [SerializeField] private Material ballMaterial;

    [Header("Spin")]
    [SerializeField] private Vector3 spinAxis = new Vector3(0.25f, 1f, 0f);
    [SerializeField] private float spinDegreesPerSecond = 60f;
    [SerializeField] private Vector3 lightDirection = new Vector3(-0.4f, 0.6f, -0.7f);

    [Header("Drag Spin")]
    [SerializeField] private float dragSensitivity = 0.65f;
    [SerializeField] private float maxDragSpeed = 720f;
    [SerializeField] private float momentumDecay = 3f;

    private static readonly int MapTexId = Shader.PropertyToID("_MapTex");
    private static readonly int RotationId = Shader.PropertyToID("_Rotation");
    private static readonly int SphereId = Shader.PropertyToID("_Sphere");
    private static readonly int LightDirId = Shader.PropertyToID("_LightDir");

    private static Texture2D placeholderMap;

    private Material instance;
    private SkinData currentSkin;
    private Quaternion spin = Quaternion.identity;

    private Vector3 defaultAxis;
    private Vector3 currentAxis;
    private float currentSpeed;
    private bool dragging;

    public RectTransform Rect => (RectTransform)transform;

    public Image Image
    {
        get
        {
            if (targetImage == null) targetImage = GetComponent<Image>();
            return targetImage;
        }
    }

    private void OnValidate()
    {
        spinDegreesPerSecond = Mathf.Max(0f, spinDegreesPerSecond);
        dragSensitivity = Mathf.Max(0.01f, dragSensitivity);
        maxDragSpeed = Mathf.Max(spinDegreesPerSecond, maxDragSpeed);
        momentumDecay = Mathf.Max(0f, momentumDecay);
        if (spinAxis.sqrMagnitude < 0.0001f) spinAxis = Vector3.up;
        if (targetImage == null) targetImage = GetComponent<Image>();
    }

    private void Awake()
    {
        Image.raycastTarget = true;
        ResetSpinMode();
        EnsureMaterial();
    }

    private void OnDestroy()
    {
        if (instance != null) Destroy(instance);
    }

    private void Update()
    {
        if (instance == null) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (!dragging)
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, spinDegreesPerSecond, momentumDecay * 180f * dt);
            spin = Quaternion.Normalize(Quaternion.AngleAxis(currentSpeed * dt, currentAxis) * spin);
        }

        Apply();
    }

    public void Setup(SkinData skin)
    {
        currentSkin = skin;
        ResetSpinMode();
        EnsureMaterial();
        Apply();
    }

    // Restores the default rotation axis and speed when switching away from this ball.
    public void ResetSpinMode()
    {
        dragging = false;
        defaultAxis = spinAxis.sqrMagnitude > 0.0001f ? spinAxis.normalized : Vector3.up;
        currentAxis = defaultAxis;
        currentSpeed = spinDegreesPerSecond;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 delta = eventData.delta;
        if (delta.sqrMagnitude < 0.0001f) return;

        // Moving right (+x) spins around -Y; moving up (+y) spins around +X.
        Vector3 axis = new Vector3(delta.y, -delta.x, 0f).normalized;
        float degrees = delta.magnitude * dragSensitivity;

        spin = Quaternion.Normalize(Quaternion.AngleAxis(degrees, axis) * spin);
        currentAxis = axis;

        float dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
        currentSpeed = Mathf.Clamp(degrees / dt, spinDegreesPerSecond, maxDragSpeed);

        Apply();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        dragging = false;
    }

    private void EnsureMaterial()
    {
        if (instance != null) return;
        if (ballMaterial == null)
        {
            Debug.LogWarning("SkinSlot: assign the ball material.");
            return;
        }
        instance = new Material(ballMaterial);
        Image.material = instance;
    }

    private void Apply()
    {
        if (instance == null) return;

        Vector4 uvBounds = Image.sprite != null ? DataUtility.GetOuterUV(Image.sprite) : new Vector4(0f, 0f, 1f, 1f);
        float centerX = (uvBounds.x + uvBounds.z) * 0.5f;
        float centerY = (uvBounds.y + uvBounds.w) * 0.5f;
        float radius = Mathf.Max(0.0001f, Mathf.Min(uvBounds.z - uvBounds.x, uvBounds.w - uvBounds.y) * 0.5f);

        Vector4 sphere = new Vector4(centerX, centerY, radius, 1f);
        Vector4 rot = new Vector4(spin.x, spin.y, spin.z, spin.w);
        Vector4 light = new Vector4(lightDirection.x, lightDirection.y, lightDirection.z, 0f);
        Texture2D map = (currentSkin != null && currentSkin.Map != null) ? currentSkin.Map : GetPlaceholderMap();

        ApplyToMaterial(instance, map, sphere, rot, light);

        Material rendered = Image.materialForRendering;
        if (rendered != null && rendered != instance)
        {
            ApplyToMaterial(rendered, map, sphere, rot, light);
        }
    }

    private static void ApplyToMaterial(Material mat, Texture2D map, Vector4 sphere, Vector4 rot, Vector4 light)
    {
        if (map != null) mat.SetTexture(MapTexId, map);
        mat.SetVector(SphereId, sphere);
        mat.SetVector(RotationId, rot);
        mat.SetVector(LightDirId, light);
    }

    private static Texture2D GetPlaceholderMap()
    {
        if (placeholderMap != null) return placeholderMap;

        const int width = 64;
        const int height = 32;
        placeholderMap = new Texture2D(width, height, TextureFormat.RGBA32, false);
        placeholderMap.wrapMode = TextureWrapMode.Repeat;
        placeholderMap.filterMode = FilterMode.Point;

        Color32 red = new Color32(220, 70, 70, 255);
        Color32 cream = new Color32(240, 230, 200, 255);
        Color32 blue = new Color32(70, 110, 220, 255);
        Color32 green = new Color32(80, 190, 110, 255);

        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color32 color = (x / 8) % 2 == 0 ? red : cream;
                if (y >= height - 5) color = blue;
                else if (y < 5) color = green;
                pixels[y * width + x] = color;
            }
        }

        placeholderMap.SetPixels32(pixels);
        placeholderMap.Apply();
        return placeholderMap;
    }
}