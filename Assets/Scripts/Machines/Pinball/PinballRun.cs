using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PinballRun : MonoBehaviour
{
    private enum State { Idle, Playing, Between, Summary }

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

    [Header("Rounds")]
    [SerializeField] private int[] roundTargets = { 500, 1000, 2000, 3500, 5000, 7500, 10000, 14000, 19000, 25000 };

    [Header("Endless")]
    [SerializeField] private float endlessGrowth = 1.5f;
    [SerializeField] private float endlessGrowthStep = 0.1f;
    [SerializeField, Range(0, 100)] private int endlessPayoutPercent = 100;

    [Header("Tickets")]
    [SerializeField] private int pointsPerTicket = 100;
    [SerializeField, Range(0, 100)] private int lossPayoutPercent = 30;

    [Header("Input")]
    [SerializeField] private Key retireKey = Key.R;

    [Header("Timing (seconds)")]
    [SerializeField] private float roundEndDelay = 2f;

    // Keeps the target inside an int, however far the endless mode goes.
    private const int MaxTarget = 1000000000;

    private State state = State.Idle;
    private int roundIndex;
    private int wallet;
    private int bonusTickets;
    private int totalScore;
    private int ticketsEarned;
    private bool targetReached;
    private bool runOver;
    private float delayTimer;
    private RunResult result;

    public event Action<int> RoundChanged;
    public event Action<int> TargetChanged;
    public event Action<int> WalletChanged;
    public event Action TargetReachedEvent;
    public event Action RoundBegan;
    public event Action RoundEnded;
    public event Action<RunResult> RunEnded;

    // Rounds count from 1 on screen.
    public int Round => roundIndex + 1;
    public int Target => TargetFor(roundIndex);
    public int Wallet => wallet;
    public bool IsTargetReached => targetReached;

    // The name of the retire key as the player's keyboard shows it.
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

    private void OnValidate()
    {
        if (roundTargets == null || roundTargets.Length == 0) roundTargets = new int[] { 1000 };
        for (int i = 0; i < roundTargets.Length; i++) roundTargets[i] = Mathf.Max(1, roundTargets[i]);

        endlessGrowth = Mathf.Max(1.01f, endlessGrowth);
        endlessGrowthStep = Mathf.Max(0f, endlessGrowthStep);
        pointsPerTicket = Mathf.Max(1, pointsPerTicket);
        roundEndDelay = Mathf.Max(0f, roundEndDelay);
        if (controller == null) controller = GetComponent<MachineSceneController>();
        if (game == null) game = GetComponent<PinballGame>();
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
        else if (state == State.Between)
        {
            WaitBetween();
        }
    }

    // After the last round the target keeps growing, a bit faster every round.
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

    private void WaitBetween()
    {
        // Clamped so a browser hiccup doesn't make the timer jump.
        delayTimer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (delayTimer > 0f) return;

        if (runOver)
        {
            // The summary panel takes it from here and calls back with the player's choice.
            state = State.Summary;
            RunEnded?.Invoke(result);
            return;
        }

        // The shop between rounds goes here later. For now the next round starts by itself.
        roundIndex++;
        StartRound();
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
        bonusTickets = 0;
        totalScore = 0;
        ticketsEarned = 0;
        runOver = false;

        game.BeginRun();
        WalletChanged?.Invoke(wallet);
        StartRound();
    }

    private void StartRound()
    {
        targetReached = false;
        state = State.Playing;

        RoundChanged?.Invoke(Round);
        TargetChanged?.Invoke(Target);
        RoundBegan?.Invoke();

        game.BeginRound();
    }

    // Called by the summary panel.
    public void PlayAgain()
    {
        if (state != State.Summary) return;

        BeginRun();
    }

    // Keeps the run going past the last round. The tickets so far are already paid.
    public void GoEndless()
    {
        if (state != State.Summary || !result.CanGoEndless) return;

        wallet = 0;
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

    private void OnScoreAdded(int amount)
    {
        if (state != State.Playing) return;

        wallet += amount;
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

        // Out of lives, or the final round is cleared: the run is over.
        if (ballsLeft <= 0 || (targetReached && IsFinalRound))
        {
            FinishRun();
            return;
        }

        // The ball lost after the target still counts, and sends the player on.
        if (targetReached)
        {
            EndRound();
            return;
        }

        game.SpawnBall();
    }

    // Leaves the round with every life still in hand.
    private void Retire()
    {
        game.StopRound();

        if (IsFinalRound) FinishRun();
        else EndRound();
    }

    private void EndRound()
    {
        state = State.Between;
        delayTimer = roundEndDelay;
        RoundEnded?.Invoke();
    }

    // Tickets are paid here, and only here.
    private void FinishRun()
    {
        bool won = IsFinalRound && targetReached;
        bool endless = InEndless;

        int percent = won ? 100 : (endless ? endlessPayoutPercent : lossPayoutPercent);
        int total = (wallet / pointsPerTicket + bonusTickets) * percent / 100;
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