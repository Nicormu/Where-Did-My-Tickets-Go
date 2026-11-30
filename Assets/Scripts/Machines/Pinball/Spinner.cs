using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Spinner : MonoBehaviour
{
    [SerializeField] private PinballGame game;
    [SerializeField] private int points = 100;
    [SerializeField] private int tickets = 0;
    [SerializeField] private float kickSpeed = 10f;

    private void OnValidate()
    {
        points = Mathf.Max(0, points);
        tickets = Mathf.Max(0, tickets);
        kickSpeed = Mathf.Max(0f, kickSpeed);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PinballBall ball)) return;

        Vector2 away = ((Vector2)ball.transform.position - (Vector2)transform.position).normalized;
        ball.Body.linearVelocity = away * kickSpeed;

        game.AddScore(points);
        game.AddTickets(tickets);
    }
}