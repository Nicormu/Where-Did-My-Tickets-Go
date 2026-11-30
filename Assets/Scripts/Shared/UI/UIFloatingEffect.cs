using UnityEngine;

public class UIFloatingEffect : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private RectTransform targetTransform;

    [Header("Movement")]
    [SerializeField] private Vector2 amplitude = new Vector2(0f, 10f);
    [SerializeField] private float frequency = 2f;

    [Header("Rotation (optional)")]
    [SerializeField] private float tiltAngle = 2f;
    [SerializeField] private float tiltFrequency = 1.5f;

    [Header("Timing")]
    [SerializeField] private bool randomizeStart = true;

    private Vector2 basePosition;
    private Quaternion baseRotation;
    private float phase;
    private float tiltPhase;

    public float Frequency
    {
        get => frequency;
        set => frequency = Mathf.Max(0f, value);
    }

    private void OnValidate()
    {
        frequency = Mathf.Max(0f, frequency);
        tiltFrequency = Mathf.Max(0f, tiltFrequency);
        if (targetTransform == null) targetTransform = GetComponent<RectTransform>();
    }

    private void Awake()
    {
        if (targetTransform == null) targetTransform = GetComponent<RectTransform>();

        basePosition = targetTransform.anchoredPosition;
        baseRotation = targetTransform.localRotation;

        if (randomizeStart)
        {
            phase = Random.Range(0f, 100f);
            tiltPhase = Random.Range(0f, 100f);
        }
    }

    private void OnDisable()
    {
        if (targetTransform != null)
        {
            targetTransform.anchoredPosition = basePosition;
            targetTransform.localRotation = baseRotation;
        }
    }

    private void Update()
    {
        if (targetTransform == null) return;

        float dt = Time.unscaledDeltaTime;
        phase += dt * frequency;
        tiltPhase += dt * tiltFrequency;

        float offsetX = Mathf.Sin(phase) * amplitude.x;
        float offsetY = Mathf.Sin(phase) * amplitude.y;
        targetTransform.anchoredPosition = basePosition + new Vector2(offsetX, offsetY);

        if (tiltAngle > 0f)
        {
            float angle = Mathf.Sin(tiltPhase) * tiltAngle;
            targetTransform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}