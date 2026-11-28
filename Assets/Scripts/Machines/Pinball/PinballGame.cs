using System;
using UnityEngine;

public class PinballGame : MonoBehaviour
{
    private enum State { Idle, Ready, InPlay }

    [Header("Pieces")]
    [SerializeField] private Plunger plunger;
    [SerializeField] private PinballBall ballPrefab;
    [SerializeField] private Transform launchPoint;

    [Header("Run")]
    [SerializeField] private int startingBalls = 3;

    [Header("Stuck ball")]
    [SerializeField] private float stuckSpeed = 0.2f;
    [SerializeField] private float stuckTime = 4f;

    [Header("Physics")]
    [SerializeField] private float physicsStep = 0.01f;

    private State state = State.Idle;
    private PinballBall ball;
    private int score;
    private int ballsLeft;
    private float stuckTimer;
    private float previousStep;

    public event Action<int> ScoreChanged;
    public event Action<int> BallsChanged;
    public event Action<int> ScoreAdded;
    public event Action<int> TicketsAdded;
    public event Action<int> BallLost;

    // Score of the current round only.
    public int Score => score;
    public int BallsLeft => ballsLeft;
    public bool IsRunning => state == State.Ready || state == State.InPlay;

    // The ball in play, or null between balls. The camera follows it.
    public PinballBall Ball => ball;

    private void OnValidate()
    {
        startingBalls = Mathf.Max(1, startingBalls);
        stuckSpeed = Mathf.Max(0f, stuckSpeed);
        stuckTime = Mathf.Max(0.5f, stuckTime);
        physicsStep = Mathf.Clamp(physicsStep, 0.002f, 0.02f);
    }

    private void Awake()
    {
        previousStep = Time.fixedDeltaTime;
        Time.fixedDeltaTime = physicsStep;
    }

    private void OnDestroy()
    {
        if (previousStep > 0f) Time.fixedDeltaTime = previousStep;
    }

    private void Update()
    {
        if (state != State.InPlay || ball == null) return;

        // A ball that keeps moving is never stuck.
        if (ball.Body.linearVelocity.sqrMagnitude > stuckSpeed * stuckSpeed)
        {
            stuckTimer = 0f;
            return;
        }

        // Clamped so a browser hiccup doesn't make the timer jump.
        stuckTimer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (stuckTimer >= stuckTime) ReturnBallToPlunger();
    }

    // The balls are the lives of the whole run, so only a new run refills them.
    public void BeginRun()
    {
        ballsLeft = startingBalls;
        BallsChanged?.Invoke(ballsLeft);
    }

    public void BeginRound()
    {
        score = 0;
        ScoreChanged?.Invoke(score);
        SpawnBall();
    }

    // Ends the round without losing a ball, used when the player retires.
    public void StopRound()
    {
        if (ball != null)
        {
            plunger.Disarm();
            Destroy(ball.gameObject);
            ball = null;
        }

        state = State.Idle;
    }

    public void AddScore(int amount)
    {
        if (!IsRunning) return;

        score += amount;
        ScoreChanged?.Invoke(score);
        ScoreAdded?.Invoke(amount);
    }

    public void AddTickets(int amount)
    {
        if (!IsRunning || amount <= 0) return;

        TicketsAdded?.Invoke(amount);
    }

    public void BallDrained(PinballBall drained)
    {
        if (!IsRunning || drained != ball) return;

        plunger.Disarm();
        Destroy(ball.gameObject);
        ball = null;
        state = State.Idle;

        ballsLeft--;
        BallsChanged?.Invoke(ballsLeft);

        // PinballRun decides what comes next: another ball, the shop or the end of the run.
        BallLost?.Invoke(ballsLeft);
    }

    public void SpawnBall()
    {
        ball = Instantiate(ballPrefab, launchPoint.position, Quaternion.identity);
        stuckTimer = 0f;
        state = State.Ready;
        plunger.Arm(ball.Body, OnBallLaunched);
    }

    // Puts a stuck ball back on the plunger. It doesn't cost a life.
    private void ReturnBallToPlunger()
    {
        ball.Body.linearVelocity = Vector2.zero;
        ball.Body.angularVelocity = 0f;
        ball.Body.position = launchPoint.position;
        ball.transform.position = launchPoint.position;

        stuckTimer = 0f;
        state = State.Ready;
        plunger.Arm(ball.Body, OnBallLaunched);
    }

    private void OnBallLaunched()
    {
        stuckTimer = 0f;
        state = State.InPlay;
    }
}