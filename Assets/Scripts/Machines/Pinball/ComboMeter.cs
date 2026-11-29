using System;
using UnityEngine;

public class ComboMeter : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private PinballRun run;

    [Header("Combo")]
    [SerializeField] private float breakSeconds = 3f;
    [SerializeField] private float bonusPerHit = 0.1f;
    [SerializeField] private float maxMultiplier = 5f;

    [Header("Spinner")]
    [SerializeField] private bool resetOnPay = true;

    private int hits;
    private float timer;
    private bool paying;

    // Fires when the combo goes up or breaks.
    public event Action Changed;

    public int Hits => hits;

    // x1 with no combo. Only the spinner bonus uses it.
    public float Multiplier => Mathf.Min(1f + hits * bonusPerHit, maxMultiplier);

    private void OnValidate()
    {
        breakSeconds = Mathf.Max(0.1f, breakSeconds);
        bonusPerHit = Mathf.Max(0f, bonusPerHit);
        maxMultiplier = Mathf.Max(1f, maxMultiplier);
        if (game == null) game = GetComponent<PinballGame>();
        if (run == null) run = GetComponent<PinballRun>();
    }

    private void Start()
    {
        game.ScoreAdded += OnScoreAdded;
        game.BallLost += OnBallLost;
        run.RoundBegan += Clear;
    }

    private void OnDestroy()
    {
        if (game != null)
        {
            game.ScoreAdded -= OnScoreAdded;
            game.BallLost -= OnBallLost;
        }

        if (run != null) run.RoundBegan -= Clear;
    }

    private void Update()
    {
        if (hits == 0) return;

        // Clamped so a browser hiccup doesn't make the timer jump.
        timer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (timer <= 0f) Clear();
    }

    // The spinner pays through here, so its bonus doesn't count as a hit of the combo.
    public int PayBonus(RecentPoints recent, float factor)
    {
        paying = true;
        int paid = recent.Pay(factor * Multiplier);
        paying = false;

        if (paid > 0 && resetOnPay) Clear();
        return paid;
    }

    private void OnScoreAdded(int amount)
    {
        if (paying || amount <= 0) return;

        hits++;
        timer = breakSeconds;
        Changed?.Invoke();
    }

    private void OnBallLost(int ballsLeft)
    {
        Clear();
    }

    private void Clear()
    {
        if (hits == 0) return;

        hits = 0;
        timer = 0f;
        Changed?.Invoke();
    }
}