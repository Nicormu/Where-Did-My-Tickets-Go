using UnityEngine;

[RequireComponent(typeof(Camera))]
public class PinballCamera : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private PinballGame game;

    [Header("Table limits")]
    [SerializeField] private Transform tableBottom;
    [SerializeField] private Transform tableTop;

    [Header("Follow")]
    [SerializeField] private float smoothTime = 0.2f;
    [SerializeField] private float verticalOffset = 0f;

    private float velocityY;

    private void OnValidate()
    {
        smoothTime = Mathf.Max(0.01f, smoothTime);
        if (targetCamera == null) targetCamera = GetComponent<Camera>();
    }

    private void Awake()
    {
        if (targetCamera == null) targetCamera = GetComponent<Camera>();
    }

    private void Start()
    {
        if (game == null || tableBottom == null || tableTop == null)
        {
            Debug.LogWarning("PinballCamera: assign Game, Table Bottom and Table Top.");
            enabled = false;
            return;
        }

        // Starts at the bottom of the table, where the flippers and the plunger are.
        SetY(ClampY(tableBottom.position.y));
    }

    private void LateUpdate()
    {
        // Clamped so a browser hiccup doesn't make the camera jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        // Without a ball the camera stays where it is.
        float target = transform.position.y;
        if (game.Ball != null) target = game.Ball.transform.position.y + verticalOffset;

        target = ClampY(target);
        float y = Mathf.SmoothDamp(transform.position.y, target, ref velocityY, smoothTime, Mathf.Infinity, dt);
        SetY(y);
    }

    // Keeps the view inside the table. If the table is shorter than the view, it centers on it.
    private float ClampY(float y)
    {
        float half = targetCamera.orthographicSize;
        float min = tableBottom.position.y + half;
        float max = tableTop.position.y - half;

        if (min > max) return (tableBottom.position.y + tableTop.position.y) * 0.5f;
        return Mathf.Clamp(y, min, max);
    }

    private void SetY(float y)
    {
        Vector3 position = transform.position;
        position.y = y;
        transform.position = position;
    }
}