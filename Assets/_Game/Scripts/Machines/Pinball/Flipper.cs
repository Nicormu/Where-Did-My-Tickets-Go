using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class Flipper : MonoBehaviour
{
    public enum Side { Left, Right }

    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private Rigidbody2D rb;

    [Header("Input")]
    [SerializeField] private Side side = Side.Left;

    [Header("Angles & Speed")]
    [SerializeField] private float swingAngle = 55f;
    [SerializeField] private float flipSpeed = 3000f;
    [SerializeField] private float returnSpeed = 1500f;
    [SerializeField] private bool invertDirection = false;

    private bool pressed;
    private float restAngle;
    private float raisedAngle;
    private float currentAngle;

    public bool IsPressed => pressed;

    // From the rest pose to the raised one, with its direction.
    public float SwingOffset => raisedAngle - restAngle;

    private void OnValidate()
    {
        swingAngle = Mathf.Max(0f, swingAngle);
        flipSpeed = Mathf.Max(100f, flipSpeed);
        returnSpeed = Mathf.Max(100f, returnSpeed);
        if (rb == null) rb = GetComponent<Rigidbody2D>();
    }

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();

        // Kinematic gives full control, with no joint bounce.
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // The angle you placed it at in the scene is the rest pose.
        restAngle = rb.rotation;

        float dir = (side == Side.Left) ? 1f : -1f;
        if (invertDirection) dir = -dir;

        raisedAngle = restAngle + (swingAngle * dir);
        currentAngle = restAngle;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool hasInput = kb != null || mouse != null || Touchscreen.current != null;
        bool canFlip = hasInput && (game == null || game.IsRunning);

        if (!canFlip)
        {
            pressed = false;
            return;
        }

        bool key = kb != null && (side == Side.Left
            ? kb.aKey.isPressed || kb.leftArrowKey.isPressed
            : kb.dKey.isPressed || kb.rightArrowKey.isPressed);

        bool click = mouse != null && (side == Side.Left
            ? mouse.leftButton.isPressed
            : mouse.rightButton.isPressed);

        bool touch = side == Side.Left ? TouchZones.LeftHeld : TouchZones.RightHeld;

        pressed = key || click || touch;
    }

    private void FixedUpdate()
    {
        float targetAngle = pressed ? raisedAngle : restAngle;
        float speed = pressed ? flipSpeed : returnSpeed;

        if (!Mathf.Approximately(currentAngle, targetAngle))
        {
            // MoveTowards stops exactly on the angle, so there is no bounce.
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, speed * Time.fixedDeltaTime);
            // MoveRotation turns the collider, so it pushes the ball.
            rb.MoveRotation(currentAngle);
        }
    }
}