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

    public int Hits => hits;
    public bool IsPaying => paying;
    public bool IsActive => hits > 0;
    public float Multiplier => hits <= 0 ? 1f : Mathf.Min(1f + (hits - 1) * bonusPerHit, maxMultiplier);
    public float MaxProgress => maxMultiplier <= 1f ? 1f : Mathf.Clamp01((Multiplier - 1f) / (maxMultiplier - 1f));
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

        timer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f) * timeScale;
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
        if (hits < minHitsToPay) return 0;

        int paid = 0;
        int windowPoints = targetRecent != null ? targetRecent.Points : 0;
        int scoreBefore = game != null ? game.Score : 0;
        float totalFactor = factor * Multiplier;

        paying = true;
        if (targetRecent != null)
        {
            paid = targetRecent.Pay(totalFactor);
        }
        paying = false;

        if (paid > 0)
        {
            Paid?.Invoke(windowPoints, totalFactor, paid, scoreBefore, scoreBefore + paid);
        }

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

            paying = true;
            int paid = recent.Pay(totalFactor);
            paying = false;

            if (paid > 0)
            {
                Paid?.Invoke(windowPoints, totalFactor, paid, scoreBefore, scoreBefore + paid);
            }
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