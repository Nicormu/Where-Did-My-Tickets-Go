using System;
using UnityEngine;

public class ComboMeter : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private PinballRun run;
    [SerializeField] private RecentPoints recent;

    [Header("Combo")]
    [SerializeField] private float breakSeconds = 3f;
    [SerializeField] private float bonusPerHit = 0.1f;
    [SerializeField] private float maxMultiplier = 5f;
    [SerializeField] private int minHitsToPay = 1;
    [SerializeField] private float basePayFactor = 1f;
    [SerializeField] private float finishAcceleration = 8f;

    private int hits;
    private float timer;
    private float timeScale = 1f;
    private bool paying;

    public event Action Changed;
    public event Action<int, float, int, int, int> Paid;

    // The cap from the Inspector plus what the upgrades added.
    private float CurrentMax => maxMultiplier + RunUpgrades.Total(UpgradeData.Effect.ComboMax);

    public int Hits => hits;
    public bool IsPaying => paying;
    public bool IsActive => hits > 0;
    public float Multiplier => hits <= 0 ? 1f : Mathf.Min(1f + (hits - 1) * bonusPerHit, CurrentMax);
    public float MaxProgress => CurrentMax <= 1f ? 1f : Mathf.Clamp01((Multiplier - 1f) / (CurrentMax - 1f));
    public float RemainingRatio => hits > 0 ? Mathf.Clamp01(timer / breakSeconds) : 0f;

    private void OnValidate()
    {
        breakSeconds = Mathf.Max(0.1f, breakSeconds);
        bonusPerHit = Mathf.Max(0f, bonusPerHit);
        maxMultiplier = Mathf.Max(1f, maxMultiplier);
        minHitsToPay = Mathf.Max(1, minHitsToPay);
        finishAcceleration = Mathf.Max(1f, finishAcceleration);
        if (game == null) game = GetComponent<PinballGame>();
        if (run == null) run = GetComponent<PinballRun>();
        if (recent == null) recent = GetComponent<RecentPoints>();
    }

    private void Start()
    {
        run.RoundBegan += ResetCombo;
    }

    private void OnDestroy()
    {
        if (run != null)
        {
            run.RoundBegan -= ResetCombo;
        }
    }

    private void Update()
    {
        if (hits == 0) return;

        // Time.timeScale makes the combo wait during the flipper slow motion.
        timer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f) * timeScale * Time.timeScale;
        if (timer <= 0f) EndAndPay();
    }

    public void AccelerateToFinish()
    {
        if (hits == 0) return;
        timeScale = finishAcceleration;
    }

    public void RegisterHit(int amount)
    {
        if (paying || amount <= 0) return;

        hits++;
        timer = breakSeconds;
        timeScale = 1f;
        if (recent != null) recent.AddPoints(amount);
        Changed?.Invoke();
    }

    public int PayBonus(RecentPoints targetRecent, float factor)
    {
        if (hits < minHitsToPay || targetRecent == null) return 0;

        int windowPoints = targetRecent.Points;
        int scoreBefore = game != null ? game.Score : 0;
        float totalFactor = factor * Multiplier;
        int expectedPaid = targetRecent.CalculateBonus(totalFactor);

        if (expectedPaid > 0)
        {
            Paid?.Invoke(windowPoints, totalFactor, expectedPaid, scoreBefore, scoreBefore + expectedPaid);
        }

        paying = true;
        int paid = targetRecent.Pay(totalFactor);
        paying = false;

        ResetCombo();
        return paid;
    }

    public void FlushCombo()
    {
        EndAndPay();
    }

    private void EndAndPay()
    {
        if (hits == 0) return;

        if (hits >= minHitsToPay && recent != null)
        {
            int windowPoints = recent.Points;
            int scoreBefore = game != null ? game.Score : 0;
            float totalFactor = basePayFactor * Multiplier;
            int expectedPaid = recent.CalculateBonus(totalFactor);

            if (expectedPaid > 0)
            {
                Paid?.Invoke(windowPoints, totalFactor, expectedPaid, scoreBefore, scoreBefore + expectedPaid);
            }

            paying = true;
            recent.Pay(totalFactor);
            paying = false;
        }

        ResetCombo();
    }

    private void ResetCombo()
    {
        if (recent != null) recent.ResetWindow();

        hits = 0;
        timer = 0f;
        timeScale = 1f;
        Changed?.Invoke();
    }
}