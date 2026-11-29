using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Spinner : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private RecentPoints recent;
    [SerializeField] private ComboMeter combo;

    [Header("Bonus")]
    [SerializeField] private float bonusFactor = 1f;

    private void OnValidate()
    {
        bonusFactor = Mathf.Max(0f, bonusFactor);
    }

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PinballBall ball)) return;

        // The only entrance is along the up arrow of this object. Coming from behind doesn't count.
        if (Vector2.Dot(ball.Body.linearVelocity, transform.up) <= 0f) return;

        // The combo multiplies the bonus. Without one assigned, it pays the plain bonus.
        if (combo != null) combo.PayBonus(recent, bonusFactor);
        else recent.Pay(bonusFactor);
    }
}