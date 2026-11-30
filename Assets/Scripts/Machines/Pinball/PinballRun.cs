using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class PinballRun : MonoBehaviour
{
    private enum State { Idle, Playing, SettlingBall, SettlingRound, Between, Shop, Summary }

    public struct RunResult
    {
        public bool Won;
        public bool Endless;
        public bool CanGoEndless;
        public int RoundsCleared;
        public int TotalScore;
        public int BallsLeft;
        public int Wallet;
        public int Tickets;
    }

    [Header("Pieces")]
    [SerializeField] private MachineSceneController controller;
    [SerializeField] private MachineTutorial tutorial;
    [SerializeField] private PinballGame game;
    [SerializeField] private ComboMeter combo;
    [SerializeField] private PinballHud hud;

    [Header("Rounds")]
    [SerializeField] private int[] roundTargets = { 500, 1000, 2000, 3500, 5000, 7500, 10000, 14000, 19000, 25000 };

    [Header("Endless")]
    [SerializeField] private float endlessGrowth = 1.5f;
    [SerializeField] private float endlessGrowthStep = 0.1f;
    [SerializeField, Range(0, 100)] private int endlessPayoutPercent = 100;

    [Header("Wallet")]
    [SerializeField] private float walletPerPoint = 1f;

    [Header("Tickets")]
    [SerializeField, FormerlySerializedAs("pointsPerTicket")] private int walletPerTicket = 100;
    [SerializeField, Range(0, 100)] private int lossPayoutPercent = 30;

    [Header("Input")]
    [SerializeField] private Key retireKey = Key.R;

    [Header("Timing (seconds)")]
    [SerializeField] private float roundEndDelay = 2f;

    private const int MaxTarget = 1000000000;

    private State state = State.Idle;
    private int roundIndex;
    private int wallet;
    private float walletCarry;
    private int roundStartWallet;
    private int bonusTickets;
    private int totalScore;
    private int ticketsEarned;
    private bool targetReached;
    private bool runOver;
    private bool retiredByPlayer;
    private float delayTimer;
    private RunResult result;

    public event Action<int> RoundChanged;
    public event Action<int> TargetChanged;
    public event Action<int> WalletChanged;
    public event Action TargetReachedEvent;
    public event Action RoundBegan;
    public event Action RoundEnded;
    public event Action ShopOpened;
    public event Action<RunResult> RunEnded;

    public int Round => roundIndex + 1;
    public int Target => TargetFor(roundIndex);
    public int Wallet => wallet;
    public bool IsTargetReached => targetReached;
    public int RoundStartWallet => roundStartWallet;
    public int AmountRounds => roundTargets.Length;

    public string RetireKeyName
    {
        get
        {
            Keyboard kb = Keyboard.current;
            return kb != null ? kb[retireKey].displayName : retireKey.ToString();
        }
    }

    private bool IsFinalRound => roundIndex == roundTargets.Length - 1;
    private bool InEndless => roundIndex >= roundTargets.Length;

    private bool IsSettled
    {
        get
        {
            if (combo != null && combo.IsActive) return false;
            if (hud != null && hud.IsAnimatingScore) return false;
            return true;
        }
    }

    private void OnValidate()
    {
        if (roundTargets == null || roundTargets.Length == 0) roundTargets = new int[] { 1000 };
        for (int i = 0; i < roundTargets.Length; i++) roundTargets[i] = Mathf.Max(1, roundTargets[i]);

        endlessGrowth = Mathf.Max(1.01f, endlessGrowth);
        endlessGrowthStep = Mathf.Max(0f, endlessGrowthStep);
        walletPerPoint = Mathf.Max(0f, walletPerPoint);
        walletPerTicket = Mathf.Max(1, walletPerTicket);
        roundEndDelay = Mathf.Max(0f, roundEndDelay);
        if (controller == null) controller = GetComponent<MachineSceneController>();
        if (game == null) game = GetComponent<PinballGame>();
        if (combo == null) combo = GetComponent<ComboMeter>();
    }

    private void Start()
    {
        controller.RunStarted += OnRunStarted;
        game.ScoreAdded += OnScoreAdded;
        game.TicketsAdded += OnTicketsAdded;
        game.BallLost += OnBallLost;
    }

    private void OnDestroy()
    {
        if (controller != null) controller.RunStarted -= OnRunStarted;

        if (game != null)
        {
            game.ScoreAdded -= OnScoreAdded;
            game.TicketsAdded -= OnTicketsAdded;
            game.BallLost -= OnBallLost;
        }
    }

    private void Update()
    {
        if (state == State.Playing)
        {
            ReadRetire();
        }
        else if (state == State.SettlingBall)
        {
            WaitBallSettle();
        }
        else if (state == State.SettlingRound)
        {
            WaitRoundSettle();
        }
        else if (state == State.Between)
        {
            WaitBetween();
        }
    }

    private int TargetFor(int index)
    {
        int last = roundTargets.Length - 1;
        if (index <= last) return roundTargets[Mathf.Max(0, index)];

        double value = roundTargets[last];
        double growth = endlessGrowth;
        for (int i = last + 1; i <= index; i++)
        {
            value = Math.Min(value * growth, MaxTarget);
            growth += endlessGrowthStep;
        }

        return (int)value;
    }

    private void ReadRetire()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !targetReached) return;

        if (kb[retireKey].wasPressedThisFrame) Retire();
    }

    private void WaitBallSettle()
    {
        if (!IsSettled) return;

        if (targetReached)
        {
            FinalizeRoundOutcome(false);
            return;
        }

        state = State.Playing;
        game.SpawnBall();
    }

    private void WaitRoundSettle()
    {
        if (!IsSettled) return;

        FinalizeRoundOutcome(retiredByPlayer);
    }

    private void FinalizeRoundOutcome(bool retired)
    {
        game.StopRound();

        if (retired)
        {
            if (IsFinalRound) FinishRun();
            else EndRound();
            return;
        }

        if (game.BallsLeft <= 0 || (targetReached && IsFinalRound))
        {
            FinishRun();
            return;
        }

        EndRound();
    }

    private void WaitBetween()
    {
        delayTimer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (delayTimer > 0f) return;

        if (runOver)
        {
            state = State.Summary;
            RunEnded?.Invoke(result);
            return;
        }

        state = State.Shop;
        ShopOpened?.Invoke();
    }

    private void OnRunStarted()
    {
        if (state != State.Idle) return;

        if (tutorial != null) tutorial.ShowIfNeeded(BeginRun);
        else BeginRun();
    }

    private void BeginRun()
    {
        roundIndex = 0;
        wallet = 0;
        walletCarry = 0f;
        bonusTickets = 0;
        totalScore = 0;
        ticketsEarned = 0;
        runOver = false;

        RunUpgrades.Reset();
        game.BeginRun();
        WalletChanged?.Invoke(wallet);
        StartRound();
    }

    private void StartRound()
    {
        targetReached = false;
        retiredByPlayer = false;
        roundStartWallet = wallet;
        state = State.Playing;

        RoundChanged?.Invoke(Round);
        TargetChanged?.Invoke(Target);
        RoundBegan?.Invoke();

        game.BeginRound();
    }

    public void ContinueFromShop()
    {
        if (state != State.Shop) return;

        roundIndex++;
        StartRound();
    }

    public bool TrySpend(int amount)
    {
        if (state != State.Shop || amount < 0 || amount > wallet) return false;

        wallet -= amount;
        WalletChanged?.Invoke(wallet);
        return true;
    }

    public bool TryBuy(UpgradeData upgrade)
    {
        if (upgrade == null || RunUpgrades.IsMaxed(upgrade)) return false;
        if (!TrySpend(upgrade.Price)) return false;

        RunUpgrades.Add(upgrade);

        if (upgrade.Kind == UpgradeData.Effect.ExtraBalls)
        {
            game.AddBalls(Mathf.RoundToInt(upgrade.ValuePerLevel));
        }

        return true;
    }

    public void PlayAgain()
    {
        if (state != State.Summary) return;

        BeginRun();
    }

    public void GoEndless()
    {
        if (state != State.Summary || !result.CanGoEndless) return;

        wallet = 0;
        walletCarry = 0f;
        bonusTickets = 0;
        runOver = false;
        WalletChanged?.Invoke(wallet);

        roundIndex++;
        StartRound();
    }

    public void Return()
    {
        if (state != State.Summary) return;

        state = State.Idle;
        if (controller != null) controller.EndRun();
    }

    private int ToWallet(int points)
    {
        walletCarry += points * walletPerPoint;
        int whole = Mathf.FloorToInt(walletCarry);
        walletCarry -= whole;
        return whole;
    }

    private void OnScoreAdded(int amount)
    {
        if (state != State.Playing && state != State.SettlingBall && state != State.SettlingRound) return;

        wallet += ToWallet(amount);
        totalScore += amount;
        WalletChanged?.Invoke(wallet);

        if (!targetReached && game.Score >= Target)
        {
            targetReached = true;
            TargetReachedEvent?.Invoke();
        }
    }

    private void OnTicketsAdded(int amount)
    {
        if (state != State.Playing) return;

        bonusTickets += amount;
    }

    private void OnBallLost(int ballsLeft)
    {
        if (state != State.Playing) return;

        game.Freeze();
        if (combo != null) combo.AccelerateToFinish();

        if (ballsLeft <= 0 || targetReached)
        {
            retiredByPlayer = false;
            state = State.SettlingRound;
        }
        else
        {
            state = State.SettlingBall;
        }
    }

    private void Retire()
    {
        game.Freeze();
        if (combo != null) combo.AccelerateToFinish();

        retiredByPlayer = true;
        state = State.SettlingRound;
    }

    private void EndRound()
    {
        state = State.Between;
        delayTimer = roundEndDelay;
        RoundEnded?.Invoke();
    }

    private void FinishRun()
    {
        bool won = IsFinalRound && targetReached;
        bool endless = InEndless;

        int percent = won ? 100 : (endless ? endlessPayoutPercent : lossPayoutPercent);
        int total = (wallet / walletPerTicket + bonusTickets) * percent / 100;
        if (total > 0) SaveData.AddTickets(total);
        ticketsEarned += total;

        result = new RunResult
        {
            Won = won,
            Endless = endless,
            CanGoEndless = won && game.BallsLeft > 0,
            RoundsCleared = roundIndex + (targetReached ? 1 : 0),
            TotalScore = totalScore,
            BallsLeft = game.BallsLeft,
            Wallet = wallet,
            Tickets = ticketsEarned
        };

        runOver = true;
        EndRound();
    }
}