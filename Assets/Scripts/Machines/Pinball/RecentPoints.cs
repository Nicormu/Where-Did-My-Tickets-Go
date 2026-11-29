using System.Collections.Generic;
using UnityEngine;

public class RecentPoints : MonoBehaviour
{
    private struct Entry
    {
        public float time;
        public int amount;
    }

    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private PinballRun run;

    [Header("Window (seconds)")]
    [SerializeField] private float windowSeconds = 5f;

    [Header("Bonus")]
    [SerializeField] private bool bonusCountsInWindow = false;
    [SerializeField] private bool clearOnPay = true;

    private readonly Queue<Entry> entries = new Queue<Entry>();
    private int total;
    private bool paying;

    public float WindowSeconds => windowSeconds;

    // Points scored inside the window right now.
    public int Points
    {
        get
        {
            Prune();
            return total;
        }
    }

    private void OnValidate()
    {
        windowSeconds = Mathf.Max(0.1f, windowSeconds);
        if (game == null) game = GetComponent<PinballGame>();
        if (run == null) run = GetComponent<PinballRun>();
    }

    private void Start()
    {
        game.ScoreAdded += OnScoreAdded;
        run.RoundBegan += Clear;
    }

    private void OnDestroy()
    {
        if (game != null) game.ScoreAdded -= OnScoreAdded;
        if (run != null) run.RoundBegan -= Clear;
    }

    // The upgrades will use this to stretch the window.
    public void SetWindow(float seconds)
    {
        windowSeconds = Mathf.Max(0.1f, seconds);
    }

    // Pays the points of the window times the factor as extra score. Returns what it paid.
    public int Pay(float factor)
    {
        int bonus = Mathf.RoundToInt(Points * factor);
        if (bonus <= 0) return 0;

        if (clearOnPay) Clear();

        // AddScore fires ScoreAdded right away, so the flag keeps the bonus out of the window.
        paying = !bonusCountsInWindow;
        game.AddScore(bonus);
        paying = false;

        return bonus;
    }

    private void OnScoreAdded(int amount)
    {
        if (paying || amount <= 0) return;

        entries.Enqueue(new Entry { time = Time.unscaledTime, amount = amount });
        total += amount;
    }

    private void Prune()
    {
        float limit = Time.unscaledTime - windowSeconds;
        while (entries.Count > 0 && entries.Peek().time < limit)
        {
            total -= entries.Dequeue().amount;
        }
    }

    private void Clear()
    {
        entries.Clear();
        total = 0;
    }
}