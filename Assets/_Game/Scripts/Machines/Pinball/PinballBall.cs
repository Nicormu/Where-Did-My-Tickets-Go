using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PinballBall : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Rigidbody2D body;

    [Header("Speed")]
    [SerializeField] private float maxSpeed = 25f;

    [Header("Speed growth")]
    [SerializeField] private float speedGrowthPerSecond = 0f;
    [SerializeField] private float maxExtraSpeed = 0f;

    private float speedMultiplier = 1f;
    private float flightTime;
    private bool flying;

    public Rigidbody2D Body => body;

    private void OnValidate()
    {
        maxSpeed = Mathf.Max(1f, maxSpeed);
        speedGrowthPerSecond = Mathf.Max(0f, speedGrowthPerSecond);
        maxExtraSpeed = Mathf.Max(0f, maxExtraSpeed);
        if (body == null) body = GetComponent<Rigidbody2D>();
    }

    private void Awake()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();

        // The upgrades are read once. The ball is made after the shop, so it already has them.
        speedMultiplier = RunUpgrades.BallSpeedMultiplier;
        body.gravityScale *= RunUpgrades.GravityMultiplier;
    }

    private void Update()
    {
        if (!flying) return;

        // Clamped so a browser hiccup doesn't make the time jump.
        flightTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f) * Time.timeScale;
    }

    // PinballGame calls this when the ball leaves the plunger, so the time counts from there.
    public void StartFlight()
    {
        flightTime = 0f;
        flying = true;
    }

    // A speed cap keeps the ball from tunneling through walls. It grows the longer the ball stays in play.
    private void FixedUpdate()
    {
        float extra = Mathf.Min(flightTime * speedGrowthPerSecond, maxExtraSpeed);
        float limit = (maxSpeed + extra) * speedMultiplier;

        Vector2 velocity = body.linearVelocity;
        if (velocity.sqrMagnitude > limit * limit)
        {
            body.linearVelocity = velocity.normalized * limit;
        }
    }
}