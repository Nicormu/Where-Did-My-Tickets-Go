using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BoostPad : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;

    [Header("Boost")]
    [SerializeField] private float boostSpeed = 15f;
    [SerializeField] private int points = 0;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip boostClip;

    private void OnValidate()
    {
        boostSpeed = Mathf.Max(0f, boostSpeed);
        points = Mathf.Max(0, points);
    }

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    // The ball leaves along the up arrow of this object, never slower than boostSpeed.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PinballBall ball)) return;

        float speed = Mathf.Max(ball.Body.linearVelocity.magnitude, boostSpeed);
        ball.Body.linearVelocity = (Vector2)transform.up * speed;

        SfxPlayer.Play(boostClip);
        if (points > 0 && game != null) game.AddScore(points);
    }
}