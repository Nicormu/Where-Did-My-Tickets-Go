using System.Collections.Generic;
using UnityEngine;

public class PlungerHint : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Plunger plunger;
    [SerializeField] private GameObject ghost;
    [SerializeField] private Transform ghostPlunger;
    [SerializeField] private Transform ghostBall;
    [SerializeField] private Transform ballStart;
    [SerializeField] private Transform ballEnd;

    [Header("Dim")]
    [SerializeField] private PinballGame game;
    [SerializeField] private HintDim dim;
    [SerializeField] private SpriteRenderer[] highlight;

    [Header("Key")]
    [SerializeField] private GhostKey key;

    [Header("Timing (seconds)")]
    [SerializeField] private float delay = 4f;
    [SerializeField] private float pullTime = 0.7f;
    [SerializeField] private float holdTime = 0.3f;
    [SerializeField] private float flyTime = 0.5f;
    [SerializeField] private float pauseTime = 0.4f;
    [SerializeField] private float fadeTime = 0.25f;

    [Header("Look")]
    [SerializeField] private float pullDistance = 0.5f;

    private const string DoneKey = "hint_plunger";
    private const float BallFadeTime = 0.15f;
    private const float BounceDamping = 14f;
    private const float BounceSpeed = 40f;

    private GhostFade fade;

    private Vector3 plungerStart;
    private float waitTimer;
    private float animTimer;
    private bool showing;
    private bool done;

    private void OnValidate()
    {
        delay = Mathf.Max(0f, delay);
        pullTime = Mathf.Max(0.05f, pullTime);
        holdTime = Mathf.Max(0f, holdTime);
        flyTime = Mathf.Max(0.05f, flyTime);
        pauseTime = Mathf.Max(0.05f, pauseTime);
        fadeTime = Mathf.Max(0.01f, fadeTime);
        pullDistance = Mathf.Max(0f, pullDistance);
    }

    private void Awake()
    {
        fade = new GhostFade(ghost);
        if (ghostPlunger != null) plungerStart = ghostPlunger.localPosition;
    }

    private void Start()
    {
        done = PlayerPrefs.GetInt(DoneKey, 0) == 1;
        fade.HideNow();
        if (key != null) key.SetVisible(false);
        if (plunger != null) plunger.Launched += OnLaunched;
    }

    private void OnDestroy()
    {
        if (plunger != null) plunger.Launched -= OnLaunched;
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (!done && plunger != null && plunger.IsWaiting)
        {
            if (!showing)
            {
                waitTimer += dt;
                if (waitTimer >= delay) Show();
            }
        }
        else
        {
            waitTimer = 0f;
            if (showing) Hide();
        }

        if (fade == null || fade.IsGone)
        {
            if (key != null) key.SetVisible(false);
            return;
        }

        if (showing)
        {
            float total = pullTime + holdTime + flyTime + pauseTime;
            float nextTimer = animTimer + dt;
            if (nextTimer >= total)
            {
                animTimer = nextTimer % total;
                ResetGhostBall();
            }
            else
            {
                animTimer = nextTimer;
            }
        }

        fade.Step(dt, fadeTime);
        Animate(animTimer);
    }

    private void ResetGhostBall()
    {
        if (ghostBall == null) return;

        ghostBall.localRotation = Quaternion.identity;
        if (ballStart != null) ghostBall.position = ballStart.position;

        if (ghostBall.TryGetComponent(out BallSpin spin)) spin.ResetSpin();
    }

    private void OnLaunched()
    {
        if (done) return;

        done = true;
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();
        Hide();
    }

    private void Show()
    {
        showing = true;
        animTimer = 0f;
        ResetGhostBall();
        fade.Show();
        if (key != null) key.SetVisible(true);
        Animate(0f);

        if (dim == null) return;

        if (!dim.gameObject.activeSelf) dim.gameObject.SetActive(true);
        if (!dim.enabled) dim.enabled = true;

        List<SpriteRenderer> list = new List<SpriteRenderer>();
        if (highlight != null) list.AddRange(highlight);
        fade.AddTo(list);
        dim.Show(this, list);
    }

    private void Hide()
    {
        showing = false;
        fade.Hide();
        if (dim != null) dim.Hide(this);
    }

    private void Animate(float time)
    {
        float release = pullTime + holdTime;
        bool pressed = time < release;
        float offset;

        if (pressed)
        {
            offset = -pullDistance * EaseOut(time / pullTime);
        }
        else
        {
            float since = time - release;
            offset = -pullDistance * Mathf.Exp(-BounceDamping * since) * Mathf.Cos(BounceSpeed * since);
        }

        if (key != null)
        {
            key.SetPressed(pressed);
            key.SetAlpha(fade.Alpha);
        }

        if (ghostPlunger != null) ghostPlunger.localPosition = plungerStart + Vector3.up * offset;

        float flight = Mathf.Clamp01((time - release) / flyTime);
        float ballAlpha = Mathf.Min(Mathf.Clamp01(time / BallFadeTime), Mathf.Clamp01((release + flyTime - time) / BallFadeTime));
        fade.Apply(ghostBall, ballAlpha);

        if (ghostBall == null || ballStart == null || ballEnd == null) return;

        ghostBall.position = pressed
            ? ballStart.position + Vector3.up * offset
            : Vector3.Lerp(ballStart.position, ballEnd.position, EaseOut(flight));
    }

    private static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }
}