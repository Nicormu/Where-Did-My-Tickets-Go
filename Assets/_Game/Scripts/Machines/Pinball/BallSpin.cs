using UnityEngine;

public class BallSpin : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private SpriteRenderer targetRenderer;

    [Header("Map")]
    [SerializeField] private Texture2D mapTexture;

    [Header("Look")]
    [SerializeField] private Vector3 lightDirection = new Vector3(-0.4f, 0.6f, -0.7f);
    [SerializeField] private float spinMultiplier = 1f;

    private static readonly int MapTexId = Shader.PropertyToID("_MapTex");
    private static readonly int RotationId = Shader.PropertyToID("_Rotation");
    private static readonly int SphereId = Shader.PropertyToID("_Sphere");
    private static readonly int LightDirId = Shader.PropertyToID("_LightDir");

    private MaterialPropertyBlock block;
    private Texture2D generatedMap;
    private Quaternion spin = Quaternion.identity;
    private float radius;
    private Vector3 lastPosition;
    private bool isGhost;
    private bool skipNextFrame;

    private void OnValidate()
    {
        spinMultiplier = Mathf.Max(0f, spinMultiplier);
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
    }

    private void Awake()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();

        if (targetRenderer == null || targetRenderer.sprite == null)
        {
            enabled = false;
            return;
        }

        block = new MaterialPropertyBlock();

        SkinData skin = SkinSave.Equipped;
        if (skin != null && skin.Map != null) mapTexture = skin.Map;

        if (mapTexture == null)
        {
            generatedMap = BuildPlaceholderMap();
            mapTexture = generatedMap;
        }

        Bounds bounds = targetRenderer.sprite.bounds;
        radius = Mathf.Max(0.0001f, bounds.extents.x * Mathf.Abs(transform.lossyScale.x));

        targetRenderer.GetPropertyBlock(block);
        block.SetVector(SphereId, new Vector4(bounds.center.x, bounds.center.y, bounds.extents.x, 0f));
        targetRenderer.SetPropertyBlock(block);

        lastPosition = transform.position;
        Apply();
    }

    private void OnDestroy()
    {
        if (generatedMap != null) Destroy(generatedMap);
    }

    public void ResetSpin()
    {
        isGhost = true;
        spin = Quaternion.identity;
        skipNextFrame = true;
        lastPosition = transform.position;
        if (targetRenderer != null && block != null) Apply();
    }

    private void LateUpdate()
    {
        if (isGhost)
        {
            if (skipNextFrame)
            {
                skipNextFrame = false;
                lastPosition = transform.position;
                spin = Quaternion.identity;
                Apply();
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (dt > 0.00001f)
            {
                Vector3 delta = transform.position - lastPosition;
                lastPosition = transform.position;

                if (delta.sqrMagnitude < 1f)
                {
                    Vector3 worldVel = delta / dt;
                    Vector3 localVel = Quaternion.Inverse(transform.rotation) * worldVel;
                    Vector3 axis = new Vector3(localVel.y, -localVel.x, 0f);
                    float dist = axis.magnitude * dt * spinMultiplier;

                    if (dist > 0.00001f)
                    {
                        float deg = dist / radius * Mathf.Rad2Deg;
                        spin = Quaternion.AngleAxis(deg, axis.normalized) * spin;
                        spin = Quaternion.Normalize(spin);
                    }
                }
            }

            Apply();
            return;
        }

        if (body == null) return;

        float physDt = Mathf.Min(Time.unscaledDeltaTime, 0.1f) * Time.timeScale;
        Vector3 velocity = Quaternion.Inverse(transform.rotation) * (Vector3)body.linearVelocity;
        Vector3 physAxis = new Vector3(velocity.y, -velocity.x, 0f);
        float distance = physAxis.magnitude * physDt * spinMultiplier;

        if (distance > 0.00001f)
        {
            float degrees = distance / radius * Mathf.Rad2Deg;
            spin = Quaternion.AngleAxis(degrees, physAxis.normalized) * spin;
            spin = Quaternion.Normalize(spin);
        }

        Apply();
    }

    private void Apply()
    {
        Vector3 light = Quaternion.Inverse(transform.rotation) * lightDirection;

        targetRenderer.GetPropertyBlock(block);
        block.SetTexture(MapTexId, mapTexture);
        block.SetVector(RotationId, new Vector4(spin.x, spin.y, spin.z, spin.w));
        block.SetVector(LightDirId, new Vector4(light.x, light.y, light.z, 0f));
        targetRenderer.SetPropertyBlock(block);
    }

    private static Texture2D BuildPlaceholderMap()
    {
        const int width = 64;
        const int height = 32;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Point;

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

        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}