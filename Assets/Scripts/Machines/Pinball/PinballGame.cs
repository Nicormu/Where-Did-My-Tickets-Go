using System;
using UnityEngine;

public class PinballGame : MonoBehaviour
{
    private enum State { Idle, Ready, InPlay, Ending }

    [Header("Pieces")]
    [SerializeField] private MachineSceneController controller;
    [SerializeField] private MachineTutorial tutorial;
    [SerializeField] private Plunger plunger;
    [SerializeField] private PinballBall ballPrefab;
    [SerializeField] private Transform launchPoint;

    [Header("Run")]
    [SerializeField] private int startingBalls = 3;

    [Header("Timing (seconds)")]
    [SerializeField] private float endDelay = 2f;

    [Header("Physics")]
    [SerializeField] private float physicsStep = 0.01f;

    private State state = State.Idle;
    private PinballBall ball;
    private int score;
    private int ballsLeft;
    private float endTimer;
    private float previousStep;

    public event Action<int> ScoreChanged;
    public event Action<int> BallsChanged;

    public int Score => score;
    public int BallsLeft => ballsLeft;
    public bool IsRunning => state == State.Ready || state == State.InPlay;

    private void OnValidate()
    {
        startingBalls = Mathf.Max(1, startingBalls);
        endDelay = Mathf.Max(0f, endDelay);
        physicsStep = Mathf.Clamp(physicsStep, 0.002f, 0.02f);
        if (controller == null) controller = GetComponent<MachineSceneController>();
    }

    private void Awake()
    {
        if (controller == null) controller = GetComponent<MachineSceneController>();
        previousStep = Time.fixedDeltaTime;
        Time.fixedDeltaTime = physicsStep;
        if (controller != null) controller.RunStarted += OnRunStarted;
    }

    private void OnDestroy()
    {
        if (controller != null) controller.RunStarted -= OnRunStarted;
        if (previousStep > 0f) Time.fixedDeltaTime = previousStep;
    }

    private void Update()
    {
        if (state != State.Ending) return;

        endTimer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (endTimer > 0f) return;

        state = State.Idle;
        if (controller != null) controller.EndRun();
    }

    public void AddScore(int amount)
    {
        if (!IsRunning) return;

        score += amount;
        ScoreChanged?.Invoke(score);
    }

    public void BallDrained(PinballBall drained)
    {
        if (!IsRunning || drained != ball) return;

        plunger.Disarm();
        Destroy(ball.gameObject);
        ball = null;

        ballsLeft--;
        BallsChanged?.Invoke(ballsLeft);

        if (ballsLeft > 0)
        {
            SpawnBall();
            return;
        }

        state = State.Ending;
        endTimer = endDelay;
    }

    private void OnRunStarted()
    {
        if (state != State.Idle) return;

        if (tutorial != null) tutorial.ShowIfNeeded(BeginRun);
        else BeginRun();
    }

    private void BeginRun()
    {
        score = 0;
        ballsLeft = startingBalls;
        ScoreChanged?.Invoke(score);
        BallsChanged?.Invoke(ballsLeft);

        SpawnBall();
    }

    private void SpawnBall()
    {
        ball = Instantiate(ballPrefab, launchPoint.position, Quaternion.identity);
        state = State.Ready;
        plunger.Arm(ball.Body, OnBallLaunched);
    }

    private void OnBallLaunched()
    {
        state = State.InPlay;
    }
}