using UnityEngine;
using UnityEngine.InputSystem;

public class Plunger : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Transform visual;

    [Header("Launch")]
    [SerializeField] private float minSpeed = 8f;
    [SerializeField] private float maxSpeed = 22f;

    [Header("Timing (seconds)")]
    [SerializeField] private float chargeTime = 1f;

    [Header("Look")]
    [SerializeField] private float pullDistance = 0.5f;

    private Rigidbody2D ball;
    private System.Action onLaunched;
    private Vector3 visualStart;
    private float charge;
    private bool charging;
    private int armedFrame;

    private void OnValidate()
    {
        minSpeed = Mathf.Max(0f, minSpeed);
        maxSpeed = Mathf.Max(minSpeed, maxSpeed);
        chargeTime = Mathf.Max(0.05f, chargeTime);
        pullDistance = Mathf.Max(0f, pullDistance);
    }

    private void Awake()
    {
        if (visual != null) visualStart = visual.localPosition;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (ball == null || kb == null) return;

        // The frame check avoids charging with the same Space press that started the run.
        if (!charging && kb.spaceKey.wasPressedThisFrame && Time.frameCount > armedFrame)
        {
            charging = true;
        }

        if (!charging) return;

        // Clamped so a browser hiccup doesn't make the charge jump.
        charge = Mathf.MoveTowards(charge, 1f, Mathf.Min(Time.unscaledDeltaTime, 0.1f) / chargeTime);
        ShowPull();

        if (kb.spaceKey.wasReleasedThisFrame) Launch();
    }

    // Holds the ball until the player releases Space.
    public void Arm(Rigidbody2D newBall, System.Action onFinished)
    {
        ball = newBall;
        onLaunched = onFinished;
        armedFrame = Time.frameCount;
        ResetPull();
    }

    public void Disarm()
    {
        ball = null;
        onLaunched = null;
        ResetPull();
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
    }

    private void ShowPull()
    {
        if (visual != null) visual.localPosition = visualStart - Vector3.up * (pullDistance * charge);
    }

    private void ResetPull()
    {
        charge = 0f;
        charging = false;
        if (visual != null) visual.localPosition = visualStart;
    }
}