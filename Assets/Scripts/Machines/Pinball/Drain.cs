using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Drain : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PinballBall ball)) game.BallDrained(ball);
    }
}