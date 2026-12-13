using UnityEngine;
using UnityEngine.InputSystem;

public class Plunger : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Transform visual;
    [SerializeField] private Transform spring;
    [SerializeField] private Collider2D plungerCollider;

    [Header("Launch")]
    [SerializeField] private float minSpeed = 8f;
    [SerializeField] private float maxSpeed = 22f;
    [SerializeField] private float contactDistance = 0.1f;

    [Header("Timing (seconds)")]
    [SerializeField] private float chargeTime = 1f;

    [Header("Look")]
    [SerializeField] private float pullDistance = 0.5f;

    [Header("Rebound")]
    [SerializeField] private float reboundFrequency = 6f;
    [SerializeField, Range(0.02f, 1f)] private float reboundDamping = 0.15f;

    private const float ReboundStep = 1f / 120f;
    private const float SettleDistance = 0.001f;
    private const float SettleSpeed = 0.01f;

    private Rigidbody2D ball;
    private Collider2D ballCollider;
    private System.Action onLaunched;
    private Vector3 visualStart;
    private Vector3 springStartScale;
    private float springRestLength;
    private float charge;
    private bool charging;
    private bool chargedByTouch;
    private bool touchBothLast;
    private int armedFrame;

    // How far the plunger is from rest along its up axis. Negative means pulled back.
    private float offset;
    private float velocity;
    private bool rebounding;

    public event System.Action Launched;

    // A ball is ready and the player isn't pulling yet.
    public bool IsWaiting => ball != null && !charging;

    private void OnValidate()
    {
        minSpeed = Mathf.Max(0f, minSpeed);
        maxSpeed = Mathf.Max(minSpeed, maxSpeed);
        contactDistance = Mathf.Max(0f, contactDistance);
        chargeTime = Mathf.Max(0.05f, chargeTime);
        pullDistance = Mathf.Max(0f, pullDistance);
        reboundFrequency = Mathf.Max(0.5f, reboundFrequency);
        if (plungerCollider == null) plungerCollider = GetComponent<Collider2D>();
    }

    private void Awake()
    {
        if (plungerCollider == null) plungerCollider = GetComponent<Collider2D>();
        if (visual != null) visualStart = visual.localPosition;

        if (spring != null)
        {
            springStartScale = spring.localScale;

            // The sprite needs its pivot at the bottom, so it squashes toward its base.
            SpriteRenderer springRenderer = spring.GetComponent<SpriteRenderer>();
            if (springRenderer != null && springRenderer.sprite != null)
            {
                springRestLength = springRenderer.sprite.bounds.size.y * springStartScale.y;
            }
        }
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;

        // The rebound keeps going after launch, even without a ball.
        if (rebounding) StepRebound();

        // On touch the plunger is both halves of the screen held at once.
        // It is read every frame, so holding both while the ball arrives doesn't start a charge.
        bool touchBoth = TouchZones.LeftHeld && TouchZones.RightHeld;
        bool touchStarted = touchBoth && !touchBothLast;
        touchBothLast = touchBoth;

        if (ball == null) return;

        bool spaceStarted = kb != null && kb.spaceKey.wasPressedThisFrame;

        // The frame check avoids charging with the same press that started the run.
        if (!charging && (spaceStarted || touchStarted) && Time.frameCount > armedFrame)
        {
            charging = true;
            chargedByTouch = touchStarted && !spaceStarted;
            rebounding = false;
            velocity = 0f;

            // If it was still bouncing, it keeps charging from where it is.
            charge = pullDistance > 0f ? Mathf.Clamp01(-offset / pullDistance) : 0f;
        }

        if (!charging) return;

        // Clamped so a browser hiccup doesn't make the charge jump.
        charge = Mathf.MoveTowards(charge, 1f, Mathf.Min(Time.unscaledDeltaTime, 0.1f) / chargeTime);
        offset = -pullDistance * charge;
        ShowPull();

        // Lifting either finger counts as letting go.
        bool released = chargedByTouch
            ? !touchBoth
            : kb != null && kb.spaceKey.wasReleasedThisFrame;

        if (released)
        {
            if (BallInContact()) Launch();
            else Miss();
        }
    }

    // Holds the ball until the player lets go.
    public void Arm(Rigidbody2D newBall, System.Action onFinished)
    {
        ball = newBall;
        ballCollider = newBall != null ? newBall.GetComponent<Collider2D>() : null;
        onLaunched = onFinished;
        armedFrame = Time.frameCount;
        charge = 0f;
        charging = false;
        chargedByTouch = false;
    }

    public void Disarm()
    {
        // Letting go without a launch also bounces back instead of snapping.
        if (charging) StartRebound();

        ball = null;
        ballCollider = null;
        onLaunched = null;
        charge = 0f;
        charging = false;
        chargedByTouch = false;
    }

    // Without both colliders there is nothing to measure, so it launches like before.
    private bool BallInContact()
    {
        if (plungerCollider == null || ballCollider == null) return true;

        return plungerCollider.Distance(ballCollider).distance <= contactDistance;
    }

    private void Launch()
    {
        Rigidbody2D launched = ball;
        System.Action callback = onLaunched;
        float power = charge;

        Disarm();

        // The ball goes up the direction the plunger object points to.
        launched.linearVelocity = transform.up * Mathf.Lerp(minSpeed, maxSpeed, power);
        if (callback != null) callback();
        Launched?.Invoke();
    }

    // The ball isn't touching the plunger, so nothing is launched and the ball stays armed.
    private void Miss()
    {
        charge = 0f;
        charging = false;
        chargedByTouch = false;
        StartRebound();
    }

    private void StartRebound()
    {
        velocity = 0f;
        rebounding = true;
    }

    // Damped spring back to rest. Small steps keep it stable even after a long frame.
    private void StepRebound()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        float omega = 2f * Mathf.PI * reboundFrequency;
        float stiffness = omega * omega;
        float damping = 2f * reboundDamping * omega;

        while (dt > 0f)
        {
            float step = Mathf.Min(dt, ReboundStep);
            dt -= step;

            velocity += (-stiffness * offset - damping * velocity) * step;
            offset += velocity * step;
        }

        if (Mathf.Abs(offset) < SettleDistance && Mathf.Abs(velocity) < SettleSpeed)
        {
            offset = 0f;
            velocity = 0f;
            rebounding = false;
        }

        ShowPull();
    }

    private void ShowPull()
    {
        if (visual != null) visual.localPosition = visualStart + Vector3.up * offset;

        if (spring != null && springRestLength > 0f)
        {
            // The top of the spring follows the plunger, so it never leaves a gap.
            float ratio = Mathf.Max(0.05f, (springRestLength + offset) / springRestLength);
            spring.localScale = new Vector3(springStartScale.x, springStartScale.y * ratio, springStartScale.z);
        }
    }
}