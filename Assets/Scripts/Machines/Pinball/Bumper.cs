using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Bumper : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;

    [Header("Hit")]
    [SerializeField] private int points = 100;
    [SerializeField] private int tickets = 0;
    [SerializeField] private float kickSpeed = 12f;

    [Header("Audio")]
    [SerializeField] private AudioClip hitClip;

    private void OnValidate()
    {
        points = Mathf.Max(0, points);
        tickets = Mathf.Max(0, tickets);
        kickSpeed = Mathf.Max(0f, kickSpeed);
    }

    // Sends the ball away from the center, never slower than kickSpeed.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.collider.TryGetComponent(out PinballBall ball)) return;

        Vector2 away = ((Vector2)ball.transform.position - (Vector2)transform.position).normalized;
        float speed = Mathf.Max(ball.Body.linearVelocity.magnitude, kickSpeed);
        ball.Body.linearVelocity = away * speed;

        if (hitClip != null) SfxPlayer.Play(hitClip);

        game.AddScore(points);
        game.AddTickets(tickets);
    }
}