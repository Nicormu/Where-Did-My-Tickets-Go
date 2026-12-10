using UnityEngine;
using UnityEngine.UI;

// A sun-like glow behind an icon. Goes on an Image with no sprite, square and a bit bigger than the icon.
[RequireComponent(typeof(Image))]
public class SpecialShine : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Image image;
    [SerializeField] private Material shineMaterial;

    private static readonly int TimeId = Shader.PropertyToID("_ShineTime");

    private Material instance;
    private float shineTime;

    private void OnValidate()
    {
        if (image == null) image = GetComponent<Image>();
    }

    private void Awake()
    {
        if (image == null) image = GetComponent<Image>();

        image.raycastTarget = false;

        if (shineMaterial == null)
        {
            Debug.LogWarning("SpecialShine: assign the shine material.");
            image.enabled = false;
            enabled = false;
            return;
        }

        instance = new Material(shineMaterial);
        image.material = instance;

        // Each one starts at a different moment, so the rows don't pulse together.
        shineTime = Random.Range(0f, 100f);
        instance.SetFloat(TimeId, shineTime);
    }

    private void OnDestroy()
    {
        if (instance != null) Destroy(instance);
    }

    private void Update()
    {
        // Clamped so a browser hiccup doesn't make the rays jump.
        shineTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        instance.SetFloat(TimeId, shineTime);
    }
}