using UnityEngine;

public class HitFlash : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private SpriteRenderer visual;

    [Header("Hit")]
    [SerializeField] private float popScale = 1.25f;

    [Header("Timing (seconds)")]
    [SerializeField] private float flashTime = 1f;

    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

    private MaterialPropertyBlock block;
    private Vector3 baseScale = Vector3.one;
    private bool canScale;
    private bool flashing;
    private float progress;

    private void OnValidate()
    {
        popScale = Mathf.Max(1f, popScale);
        flashTime = Mathf.Max(0.05f, flashTime);
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
    }

    private void Awake()
    {
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        if (visual == null) return;

        block = new MaterialPropertyBlock();
        baseScale = visual.transform.localScale;

        // If the sprite is on the same object as the collider, growing it would grow the collider too.
        canScale = visual.gameObject != gameObject;
        if (!canScale)
        {
            Debug.LogWarning("HitFlash: the sprite is on the same object as the collider. Move it to a child to let it grow.");
        }
    }

    private void OnDisable()
    {
        flashing = false;
        Apply(0f);
    }

    private void Update()
    {
        if (!flashing) return;

        // Clamped so a browser hiccup doesn't make the flash jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        progress = Mathf.MoveTowards(progress, 1f, dt / flashTime);

        Apply(1f - progress);

        if (progress >= 1f) flashing = false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (visual == null || !collision.collider.TryGetComponent(out PinballBall ball)) return;

        // A new hit starts the flash again.
        progress = 0f;
        flashing = true;
        Apply(1f);
    }

    // amount goes from 1 (just hit: biggest and white) to 0 (back to normal).
    private void Apply(float amount)
    {
        if (visual == null) return;

        if (canScale) visual.transform.localScale = baseScale * Mathf.Lerp(1f, popScale, amount);

        visual.GetPropertyBlock(block);
        block.SetFloat(FlashAmountId, amount);
        visual.SetPropertyBlock(block);
    }
}