using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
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
            Debug.LogWarning("BallSpin: the ball needs a SpriteRenderer with a sprite.");
            enabled = false;
            return;
        }

        block = new MaterialPropertyBlock();

        if (mapTexture == null)
        {
            generatedMap = BuildPlaceholderMap();
            mapTexture = generatedMap;
        }

        Bounds bounds = targetRenderer.sprite.bounds;

        // The real radius of the ball in the world, to know how far one turn rolls.
        radius = Mathf.Max(0.0001f, bounds.extents.x * Mathf.Abs(transform.lossyScale.x));

        // Where the sphere sits inside the sprite (its own units, before the scale).
        targetRenderer.GetPropertyBlock(block);
        block.SetVector(SphereId, new Vector4(bounds.center.x, bounds.center.y, bounds.extents.x, 0f));
        targetRenderer.SetPropertyBlock(block);

        Apply();
    }

    private void OnDestroy()
    {
        if (generatedMap != null) Destroy(generatedMap);
    }

    private void LateUpdate()
    {
        // Clamped so a browser hiccup doesn't make the ball jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        // The physics already turns the transform, so the speed is read in the ball's own frame.
        Vector3 velocity = Quaternion.Inverse(transform.rotation) * (Vector3)body.linearVelocity;

        // Rolling seen from above: the axis is perpendicular to the movement. The camera looks toward +z.
        Vector3 axis = new Vector3(velocity.y, -velocity.x, 0f);
        float distance = axis.magnitude * dt * spinMultiplier;

        if (distance > 0.00001f)
        {
            float degrees = distance / radius * Mathf.Rad2Deg;
            spin = Quaternion.AngleAxis(degrees, axis.normalized) * spin;
            spin = Quaternion.Normalize(spin);
        }

        Apply();
    }

    private void Apply()
    {
        // The light stays still on the screen even when the ball turns, so it goes in the ball's own frame.
        Vector3 light = Quaternion.Inverse(transform.rotation) * lightDirection;

        targetRenderer.GetPropertyBlock(block);
        block.SetTexture(MapTexId, mapTexture);
        block.SetVector(RotationId, new Vector4(spin.x, spin.y, spin.z, spin.w));
        block.SetVector(LightDirId, new Vector4(light.x, light.y, light.z, 0f));
        targetRenderer.SetPropertyBlock(block);
    }

    // Placeholder map, used only when no mapTexture is assigned.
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