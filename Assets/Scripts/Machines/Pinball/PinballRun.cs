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
    [SerializeField] private ShakeDetector shakeDetector;

    [Header("Upgrades")]
    [SerializeField] private UpgradeData[] upgrades;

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

    // What the shop of this round is offering, so leaving and coming back doesn't roll it again.
    private string[] shopOfferIds;
    private int shopRerollCount;

    public event Action<int> RoundChanged;
    public event Action<int> TargetChanged;
    public event Action<int> WalletChanged;
    public event Action TargetReachedEvent;
    public event Action RoundBegan;
    public event Action RoundEnded;
    public event Action ShopOpened;
    public event Action RunLeft;
    public event Action<RunResult> RunEnded;
    public event Action<UpgradeData> UpgradeBought;

    public int Round => roundIndex + 1;
    public int Target => TargetFor(roundIndex);
    public int Wallet => wallet;
    public bool IsTargetReached => targetReached;
    public int RoundStartWallet => roundStartWallet;
    public int AmountRounds => roundTargets.Length;
    public int TotalScore => totalScore;
    public UpgradeData[] Upgrades => upgrades;

    public string RetireKeyName
    {
        get
        {
            Keyboard kb = Keyboard.current;
            return kb != null ? kb[retireKey].displayName : retireKey.ToString();
        }
    }

    private string MachineId => controller != null && controller.Machine != null ? controller.Machine.Id : "";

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
        if (shakeDetector == null) shakeDetector = GetComponent<ShakeDetector>();
    }

    private void Start()
    {
        controller.RunStarted += OnRunStarted;
        controller.RunContinued += OnRunContinued;
        game.ScoreAdded += OnScoreAdded;
        game.TicketsAdded += OnTicketsAdded;
        game.BallLost += OnBallLost;

        if (shakeDetector != null) shakeDetector.Shaken += OnShakeRetire;
    }

    private void OnDestroy()
    {
        if (controller != null)
        {
            controller.RunStarted -= OnRunStarted;
            controller.RunContinued -= OnRunContinued;
        }

        if (game != null)
        {
            game.ScoreAdded -= OnScoreAdded;
            game.TicketsAdded -= OnTicketsAdded;
            game.BallLost -= OnBallLost;
        }

        if (shakeDetector != null) shakeDetector.Shaken -= OnShakeRetire;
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

    private void OnShakeRetire()
    {
        if (state != State.Playing || !targetReached) return;

        Retire();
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
        SaveRun();
        ShopOpened?.Invoke();
    }

    private void OnRunStarted()
    {
        if (state != State.Idle) return;

        RunSave.Clear(MachineId);

        if (tutorial != null) tutorial.ShowIfNeeded(BeginRun);
        else BeginRun();
    }

    private void OnRunContinued()
    {
        if (state != State.Idle) return;

        if (!RunSave.TryLoad(MachineId, out RunSave.Data data))
        {
            OnRunStarted();
            return;
        }

        roundIndex = data.RoundIndex;
        wallet = data.Wallet;
        walletCarry = 0f;
        roundStartWallet = wallet;
        bonusTickets = data.BonusTickets;
        totalScore = data.TotalScore;
        ticketsEarned = data.TicketsEarned;
        runOver = false;
        targetReached = true;

        // The shop comes back with the same offers it had when the player left.
        shopOfferIds = data.OfferIds;
        shopRerollCount = data.RerollCount;

        RunUpgrades.Restore(upgrades, data.UpgradeIds, data.UpgradeLevels);
        game.BeginRun();
        game.SetBalls(data.BallsLeft);

        WalletChanged?.Invoke(wallet);
        RoundChanged?.Invoke(Round);
        TargetChanged?.Invoke(Target);

        state = State.Shop;
        ShopOpened?.Invoke();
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
        ClearShopState();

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
        ClearShopState();

        RoundChanged?.Invoke(Round);
        TargetChanged?.Invoke(Target);
        RoundBegan?.Invoke();

        game.BeginRound();
    }

    private void ClearShopState()
    {
        shopOfferIds = null;
        shopRerollCount = 0;
    }

    public void ContinueFromShop()
    {
        if (state != State.Shop) return;

        roundIndex++;
        StartRound();
    }

    public void LeaveRun()
    {
        if (state != State.Shop) return;

        state = State.Idle;
        RunLeft?.Invoke();
        if (controller != null) controller.EndRun();
    }

    // The shop asks for what it was offering, to show the same thing again. False when it has to roll.
    public bool TryGetShopState(out string[] offerIds, out int rerollCount)
    {
        offerIds = shopOfferIds;
        rerollCount = shopRerollCount;
        return offerIds != null && offerIds.Length > 0;
    }

    // The shop tells what it is offering now, and the run saves it.
    public void SaveShop(string[] offerIds, int rerollCount)
    {
        if (state != State.Shop) return;

        shopOfferIds = offerIds;
        shopRerollCount = rerollCount;
        SaveRun();
    }

    private bool Spend(int amount)
    {
        if (state != State.Shop || amount < 0 || amount > wallet) return false;

        wallet -= amount;
        WalletChanged?.Invoke(wallet);
        return true;
    }

    public bool TrySpend(int amount)
    {
        if (!Spend(amount)) return false;

        SaveRun();
        return true;
    }

    public bool TryBuy(UpgradeData upgrade)
    {
        if (upgrade == null || RunUpgrades.IsMaxed(upgrade)) return false;
        if (!Spend(RunUpgrades.PriceOf(upgrade))) return false;

        RunUpgrades.Add(upgrade);

        if (upgrade.Kind == UpgradeData.Effect.ExtraBalls)
        {
            game.AddBalls(Mathf.RoundToInt(upgrade.ValuePerLevel));
        }

        SaveRun();
        UpgradeBought?.Invoke(upgrade);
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

    private void SaveRun()
    {
        RunUpgrades.Export(out string[] ids, out int[] amounts);

        RunSave.Save(MachineId, new RunSave.Data
        {
            RoundIndex = roundIndex,
            Wallet = wallet,
            BonusTickets = bonusTickets,
            TotalScore = totalScore,
            TicketsEarned = ticketsEarned,
            BallsLeft = game.BallsLeft,
            UpgradeIds = ids,
            UpgradeLevels = amounts,
            OfferIds = shopOfferIds ?? new string[0],
            RerollCount = shopRerollCount
        });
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

        RunSave.Clear(MachineId);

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