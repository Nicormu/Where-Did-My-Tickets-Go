using System;
using UnityEngine;

public class PinballGame : MonoBehaviour
{
    private enum State { Idle, Ready, InPlay, Frozen }

    [Header("Pieces")]
    [SerializeField] private Plunger plunger;
    [SerializeField] private PinballBall ballPrefab;
    [SerializeField] private Transform launchPoint;
    [SerializeField] private ComboMeter combo;

    [Header("Run")]
    [SerializeField] private int startingBalls = 3;

    [Header("Stuck ball")]
    [SerializeField] private float stuckSpeed = 0.2f;
    [SerializeField] private float stuckTime = 4f;
    [SerializeField] private float countdownSeconds = 3f;

    [Header("Physics")]
    [SerializeField] private float physicsStep = 0.01f;

    private readonly Collider2D[] contacts = new Collider2D[8];

    private State state = State.Idle;
    private PinballBall ball;
    private int score;
    private int ballsLeft;
    private float stuckTimer;
    private int shownCountdown;
    private float previousStep;

    public event Action<int> ScoreChanged;
    public event Action<int> BallsChanged;
    public event Action<int> ScoreAdded;
    public event Action<int> TicketsAdded;
    public event Action<int> BallLost;
    public event Action<int> StuckCountdown;

    // Only when the ball was really stuck, not when a flipper was holding it.
    public event Action BallRestarted;

    public int Score => score;
    public int BallsLeft => ballsLeft;
    public bool IsRunning => state == State.Ready || state == State.InPlay || state == State.Frozen;
    public PinballBall Ball => ball;

    private void OnValidate()
    {
        startingBalls = Mathf.Max(1, startingBalls);
        stuckSpeed = Mathf.Max(0f, stuckSpeed);
        stuckTime = Mathf.Max(0.5f, stuckTime);
        countdownSeconds = Mathf.Max(0f, countdownSeconds);
        physicsStep = Mathf.Clamp(physicsStep, 0.002f, 0.02f);
        if (combo == null) combo = GetComponent<ComboMeter>();
    }

    private void Awake()
    {
        previousStep = Time.fixedDeltaTime;
        Time.fixedDeltaTime = physicsStep;
        if (combo == null) combo = GetComponent<ComboMeter>();
    }

    private void OnDestroy()
    {
        if (previousStep > 0f) Time.fixedDeltaTime = previousStep;
    }

    private void Update()
    {
        if (state != State.InPlay || ball == null) return;

        if (ball.Body.linearVelocity.sqrMagnitude > stuckSpeed * stuckSpeed)
        {
            stuckTimer = 0f;
            ShowCountdown(0);
            return;
        }

        // Time.timeScale keeps the slow motion from counting as a stuck ball.
        stuckTimer += Mathf.Min(Time.unscaledDeltaTime, 0.1f) * Time.timeScale;
        if (stuckTimer >= stuckTime)
        {
            ReturnBallToPlunger();
            return;
        }

        float left = stuckTime - stuckTimer;
        ShowCountdown(left <= countdownSeconds ? Mathf.CeilToInt(left) : 0);
    }

    public void BeginRun()
    {
        ballsLeft = startingBalls;
        BallsChanged?.Invoke(ballsLeft);
    }

    public void AddBalls(int amount)
    {
        if (amount <= 0) return;

        ballsLeft += amount;
        BallsChanged?.Invoke(ballsLeft);
    }

    // Used when a saved run comes back, with the balls it had left.
    public void SetBalls(int amount)
    {
        ballsLeft = Mathf.Max(0, amount);
        BallsChanged?.Invoke(ballsLeft);
    }

    public void BeginRound()
    {
        score = 0;
        ScoreChanged?.Invoke(score);
        SpawnBall();
    }

    public void Freeze()
    {
        if (!IsRunning) return;

        state = State.Frozen;
        plunger.Disarm();
        ShowCountdown(0);

        if (ball != null && ball.Body != null)
        {
            ball.Body.linearVelocity = Vector2.zero;
            ball.Body.angularVelocity = 0f;
            ball.Body.simulated = false;
        }
    }

    public void StopRound()
    {
        if (ball != null)
        {
            plunger.Disarm();
            Destroy(ball.gameObject);
            ball = null;
        }

        state = State.Idle;
        ShowCountdown(0);
    }

    public void AddScore(int amount)
    {
        if (!IsRunning) return;

        amount = Mathf.RoundToInt(amount * RunUpgrades.ScoreMultiplier);
        if (amount <= 0) return;

        if (combo != null && !combo.IsPaying)
        {
            if (state == State.Frozen) return;
            combo.RegisterHit(amount);
            return;
        }

        score += amount;
        ScoreChanged?.Invoke(score);
        ScoreAdded?.Invoke(amount);
    }

    public void AddBonusScore(int amount)
    {
        if (!IsRunning || amount <= 0) return;

        score += amount;
        ScoreChanged?.Invoke(score);
        ScoreAdded?.Invoke(amount);
    }

    public void AddTickets(int amount)
    {
        if (state != State.Ready && state != State.InPlay) return;
        if (amount <= 0) return;

        TicketsAdded?.Invoke(amount);
    }

    public void BallDrained(PinballBall drained)
    {
        if ((state != State.Ready && state != State.InPlay) || drained != ball) return;

        plunger.Disarm();
        Destroy(ball.gameObject);
        ball = null;
        state = State.Frozen;
        ShowCountdown(0);

        ballsLeft--;
        BallsChanged?.Invoke(ballsLeft);

        BallLost?.Invoke(ballsLeft);
    }

    public void SpawnBall()
    {
        if (ball != null)
        {
            Destroy(ball.gameObject);
            ball = null;
        }

        ball = Instantiate(ballPrefab, launchPoint.position, Quaternion.identity);
        stuckTimer = 0f;
        state = State.Ready;
        plunger.Arm(ball.Body, OnBallLaunched);
    }

    private void ReturnBallToPlunger()
    {
        // Holding the ball on a flipper on purpose doesn't count as a real restart.
        bool heldByFlipper = TouchingFlipper();

        ball.Body.linearVelocity = Vector2.zero;
        ball.Body.angularVelocity = 0f;
        ball.Body.position = launchPoint.position;
        ball.transform.position = launchPoint.position;

        stuckTimer = 0f;
        state = State.Ready;
        ShowCountdown(0);
        plunger.Arm(ball.Body, OnBallLaunched);

        if (!heldByFlipper) BallRestarted?.Invoke();
    }

    private bool TouchingFlipper()
    {
        int count = ball.Body.GetContacts(contacts);

        for (int i = 0; i < count; i++)
        {
            if (contacts[i] != null && contacts[i].GetComponentInParent<Flipper>() != null) return true;
        }

        return false;
    }

    private void OnBallLaunched()
    {
        stuckTimer = 0f;
        state = State.InPlay;

        if (ball != null) ball.StartFlight();
    }

    private void ShowCountdown(int seconds)
    {
        if (seconds == shownCountdown) return;

        shownCountdown = seconds;
        StuckCountdown?.Invoke(seconds);
    }
}