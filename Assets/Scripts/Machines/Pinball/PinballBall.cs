using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PinballBall : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Rigidbody2D body;

    [Header("Speed")]
    [SerializeField] private float maxSpeed = 25f;

    public Rigidbody2D Body => body;

    private void OnValidate()
    {
        maxSpeed = Mathf.Max(1f, maxSpeed);
        if (body == null) body = GetComponent<Rigidbody2D>();
    }

    private void Awake()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
    }

    // A speed cap keeps the ball from tunneling through walls.
    private void FixedUpdate()
    {
        Vector2 velocity = body.linearVelocity;
        if (velocity.sqrMagnitude > maxSpeed * maxSpeed)
        {
            body.linearVelocity = velocity.normalized * maxSpeed;
        }
    }
}