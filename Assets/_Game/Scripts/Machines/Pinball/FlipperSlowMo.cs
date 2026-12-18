using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FlipperSlowMo : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private Flipper flipper;
    [SerializeField] private GameObject ghost;
    [SerializeField] private Transform ghostFlipper;
    [SerializeField] private Transform ghostBall;
    [SerializeField] private Transform ballStart;
    [SerializeField] private Transform ballHit;
    [SerializeField] private Transform ballEnd;

    [Header("Key")]
    [SerializeField] private GhostKey key;

    [Header("Dim")]
    [SerializeField] private HintDim dim;

    [Header("Slow motion")]
    [SerializeField, Range(0.0005f, 0.1f)] private float slowScale = 0.002f;
    [SerializeField] private bool onlyOnce = false;

    [Header("Timing (seconds)")]
    [SerializeField] private float fallTime = 0.8f;
    [SerializeField] private float hitTime = 0.12f;
    [SerializeField] private float flyTime = 0.5f;
    [SerializeField] private float pauseTime = 0.4f;
    [SerializeField] private float fadeTime = 0.15f;

    private const string DoneKey = "hint_flipper_";
    private const float BallFadeTime = 0.1f;

    private GhostFade fade;
    private static FlipperSlowMo current;

    private PinballBall ball;
    private Quaternion flipperStart;
    private float previousStep;
    private float animTimer;
    private bool done;

    private string PrefsKey => DoneKey + name;

    private void OnValidate()
    {
        fallTime = Mathf.Max(0.05f, fallTime);
        hitTime = Mathf.Max(0.02f, hitTime);
        flyTime = Mathf.Max(0.05f, flyTime);
        pauseTime = Mathf.Max(0.05f, pauseTime);
        fadeTime = Mathf.Max(0.01f, fadeTime);
    }

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        fade = new GhostFade(ghost);
        if (ghostFlipper != null) flipperStart = ghostFlipper.localRotation;
    }

    private void Start()
    {
        done = onlyOnce && PlayerPrefs.GetInt(PrefsKey, 0) == 1;
        fade.HideNow();
        if (key != null) key.SetVisible(false);
    }

    private void OnDisable()
    {
        if (current == this) End(false);
        if (fade != null) fade.HideNow();
        if (key != null) key.SetVisible(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryActivate(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryActivate(other);
    }

    private void TryActivate(Collider2D other)
    {
        if (done || current != null) return;
        if (!other.TryGetComponent(out PinballBall entered)) return;
        if (game == null || entered != game.Ball || !game.IsRunning || !entered.Body.simulated) return;
        if (flipper != null && flipper.IsPressed) return;

        Begin(entered);
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (current == this)
        {
            if (ball == null || ball != game.Ball || !ball.Body.simulated)
            {
                End(false);
            }
            else if (flipper != null && flipper.IsPressed)
            {
                End(true);
            }
            else
            {
                float total = fallTime + hitTime + flyTime + pauseTime;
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
        }

        if (fade == null || fade.IsGone)
        {
            if (key != null) key.SetVisible(false);
            return;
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

    private void Begin(PinballBall entered)
    {
        current = this;
        ball = entered;
        animTimer = 0f;
        ResetGhostBall();

        previousStep = Time.fixedDeltaTime;
        Time.timeScale = slowScale;
        Time.fixedDeltaTime = Mathf.Max(0.0001f, previousStep * slowScale);

        fade.Show();
        if (key != null) key.SetVisible(true);
        Animate(0f);

        if (dim == null) return;

        EnableDim();

        List<SpriteRenderer> list = new List<SpriteRenderer>();
        fade.AddTo(list);
        dim.Show(this, list);
    }

    private void EnableDim()
    {
        if (!dim.gameObject.activeInHierarchy)
        {
            Transform t = dim.transform;
            while (t != null)
            {
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                t = t.parent;
            }
        }

        if (!dim.enabled) dim.enabled = true;
    }

    private void End(bool learned)
    {
        current = null;
        ball = null;

        Time.timeScale = 1f;
        Time.fixedDeltaTime = previousStep > 0f ? previousStep : 0.01f;
        fade.Hide();
        if (dim != null) dim.Hide(this);

        if (!learned || !onlyOnce) return;

        done = true;
        PlayerPrefs.SetInt(PrefsKey, 1);
        PlayerPrefs.Save();
    }

    private void Animate(float time)
    {
        float hitStart = fallTime;
        float flyStart = hitStart + hitTime;
        float pauseStart = flyStart + flyTime;

        bool pressed = time >= hitStart && time < pauseStart;

        float raise = 0f;
        if (pressed) raise = EaseOut((time - hitStart) / hitTime);
        else if (time >= pauseStart) raise = 1f - Mathf.SmoothStep(0f, 1f, (time - pauseStart) / pauseTime);

        if (key != null)
        {
            key.SetPressed(pressed);
            key.SetAlpha(fade.Alpha);
        }

        if (ghostFlipper != null && flipper != null)
        {
            ghostFlipper.localRotation = flipperStart * Quaternion.Euler(0f, 0f, flipper.SwingOffset * raise);
        }

        float ballAlpha = Mathf.Min(Mathf.Clamp01(time / BallFadeTime), Mathf.Clamp01((pauseStart - time) / BallFadeTime));
        fade.Apply(ghostBall, ballAlpha);

        if (ghostBall == null || ballStart == null || ballHit == null || ballEnd == null) return;

        if (time < hitStart)
        {
            float t = time / fallTime;
            ghostBall.position = Curve(ballStart.position, ballHit.position, t, t * t);
        }
        else if (time < flyStart)
        {
            ghostBall.position = ballHit.position;
        }
        else
        {
            float t = Mathf.Clamp01((time - flyStart) / flyTime);
            ghostBall.position = Curve(ballHit.position, ballEnd.position, t, EaseOut(t));
        }
    }

    private static Vector3 Curve(Vector3 from, Vector3 to, float across, float up)
    {
        return new Vector3(Mathf.Lerp(from.x, to.x, across), Mathf.Lerp(from.y, to.y, up), from.z);
    }

    private static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }
}