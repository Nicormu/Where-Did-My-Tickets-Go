using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PinballHud : MonoBehaviour
{
    private enum PayPhase { None, Merging, ShowingFormula, ShowingResult, Draining }

    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private PinballRun run;
    [SerializeField] private ComboMeter combo;
    [SerializeField] private RecentPoints recent;
    [SerializeField] private GameObject panel;

    [Header("Texts")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private CountUpText scoreCounter;
    [SerializeField] private TMP_Text ballsText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private TMP_Text walletText;

    [Header("Retire hint")]
    [SerializeField] private TMP_Text retireHint;
    [SerializeField] private string retireTextKey = "hud.retire";
    [SerializeField] private string retireMobileTextKey = "hud.retire.mobile";

    [Header("Stuck hint")]
    [SerializeField] private TMP_Text stuckHint;
    [SerializeField] private string stuckTextKey = "hud.stuck";

    [Header("Combo hint")]
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private RectTransform comboBar;
    [SerializeField] private UIFloatingEffect comboEffect;
    [SerializeField] private string comboTextKey = "hud.combo";
    [SerializeField] private int minHits = 1;
    [SerializeField] private float baseFrequency = 2f;
    [SerializeField] private float frequencyPerHit = 0.35f;

    [Header("Fire effects")]
    [SerializeField] private Material comboFireMaterial;
    [SerializeField] private Material barFireMaterial;
    [SerializeField] private Gradient comboFireGradient;
    [SerializeField] private Gradient barFireGradient;

    [Header("Spinner window hint")]
    [SerializeField] private TMP_Text windowText;
    [SerializeField] private CountUpText windowCounter;
    [SerializeField] private UIFloatingEffect windowEffect;
    [SerializeField] private string windowTextKey = "hud.window";

    [Header("Pay animation")]
    [SerializeField] private float mergeDuration = 0.25f;
    [SerializeField] private float formulaDuration = 0.35f;
    [SerializeField] private float resultDuration = 0.3f;
    [SerializeField] private float resultPopScale = 1.25f;

    private static readonly int FireIntensityId = Shader.PropertyToID("_FireIntensity");

    private int shownWindow = -1;
    private int displayedScore;
    private PayPhase payPhase = PayPhase.None;
    private float phaseTimer;
    private int pendingWindowPoints;
    private float pendingMultiplier;
    private int pendingPaid;
    private int pendingScoreBefore;
    private int pendingScoreAfter;

    private Image comboBarImage;
    private Material comboFireInstance;
    private Material barFireInstance;
    private RectTransform comboRect;
    private RectTransform windowRect;
    private Vector2 comboBasePos;
    private Vector2 windowBasePos;
    private Vector3 comboBaseScale = Vector3.one;
    private Vector3 windowBaseScale = Vector3.one;
    private Color comboBaseColor = Color.white;
    private Color barBaseColor = Color.white;
    private Vector3 comboBarInitialScale = Vector3.one;

    public bool IsAnimatingScore => payPhase != PayPhase.None || (scoreCounter != null && scoreCounter.IsCounting);

    private void Awake()
    {
        if (comboBar != null)
        {
            comboBarInitialScale = comboBar.localScale;
            comboBarImage = comboBar.GetComponent<Image>();
            if (comboBarImage != null) barBaseColor = comboBarImage.color;
        }

        if (scoreCounter == null && scoreText != null) scoreCounter = scoreText.GetComponent<CountUpText>();
        if (windowCounter == null && windowText != null) windowCounter = windowText.GetComponent<CountUpText>();

        if (comboText != null)
        {
            comboRect = comboText.GetComponent<RectTransform>();
            comboBasePos = comboRect.anchoredPosition;
            comboBaseScale = comboRect.localScale;
            comboBaseColor = comboText.color;
        }

        if (windowText != null)
        {
            windowRect = windowText.GetComponent<RectTransform>();
            windowBasePos = windowRect.anchoredPosition;
            windowBaseScale = windowRect.localScale;
        }

        SetupFireMaterials();
    }

    private void SetupFireMaterials()
    {
        if (comboFireMaterial != null && comboText != null)
        {
            comboFireInstance = new Material(comboFireMaterial);
            comboFireInstance.SetFloat(FireIntensityId, 0f);
            comboText.fontMaterial = comboFireInstance;
        }

        if (barFireMaterial != null && comboBarImage != null)
        {
            barFireInstance = new Material(barFireMaterial);
            barFireInstance.SetFloat(FireIntensityId, 0f);
            comboBarImage.material = barFireInstance;
        }
    }

    private void Start()
    {
        game.ScoreChanged += ShowScore;
        game.BallsChanged += ShowBalls;
        game.StuckCountdown += ShowStuckHint;
        run.RoundChanged += ShowRound;
        run.TargetChanged += ShowTarget;
        run.WalletChanged += ShowWallet;
        run.TargetReachedEvent += ShowRetireHint;
        run.RoundBegan += OnRoundBegan;
        run.RoundEnded += OnRoundEnded;
        if (combo != null)
        {
            combo.Changed += ShowCombo;
            combo.Paid += OnComboPaid;
        }

        displayedScore = game.Score;
        if (scoreText != null) scoreText.text = displayedScore.ToString();
        ShowBalls(game.BallsLeft);
        ShowRound(run.Round);
        ShowTarget(run.Target);
        ShowWallet(run.Wallet);
        HideRetireHint();
        HideStuckHint();
        ShowCombo();
        HidePanel();
    }

    private void OnDestroy()
    {
        if (game != null)
        {
            game.ScoreChanged -= ShowScore;
            game.BallsChanged -= ShowBalls;
            game.StuckCountdown -= ShowStuckHint;
        }

        if (run != null)
        {
            run.RoundChanged -= ShowRound;
            run.TargetChanged -= ShowTarget;
            run.WalletChanged -= ShowWallet;
            run.TargetReachedEvent -= ShowRetireHint;
            run.RoundBegan -= OnRoundBegan;
            run.RoundEnded -= OnRoundEnded;
        }

        if (combo != null)
        {
            combo.Changed -= ShowCombo;
            combo.Paid -= OnComboPaid;
        }

        if (comboFireInstance != null) Destroy(comboFireInstance);
        if (barFireInstance != null) Destroy(barFireInstance);
    }

    private void Update()
    {
        UpdateComboBar();
        UpdateFireEffects();

        if (payPhase != PayPhase.None)
        {
            UpdatePayAnimation();
            return;
        }

        if (recent == null) return;

        int points = recent.Points;
        if (points == shownWindow) return;

        shownWindow = points;
        ShowWindow(points);
    }

    private void UpdateFireEffects()
    {
        bool active = combo != null && combo.Hits >= minHits;
        float comboHeat = active ? combo.MaxProgress : 0f;
        float barHeat = active ? 1f - combo.RemainingRatio : 0f;

        if (comboFireInstance != null)
        {
            comboFireInstance.SetFloat(FireIntensityId, comboHeat);
        }

        if (comboText != null && payPhase == PayPhase.None)
        {
            comboText.color = active && comboFireGradient != null
                ? comboFireGradient.Evaluate(comboHeat)
                : comboBaseColor;
        }

        if (barFireInstance != null)
        {
            barFireInstance.SetFloat(FireIntensityId, barHeat);
        }

        if (comboBarImage != null)
        {
            comboBarImage.color = active && barFireGradient != null
                ? barFireGradient.Evaluate(barHeat)
                : barBaseColor;
        }
    }

    private void UpdateComboBar()
    {
        if (comboBar == null) return;

        if (combo == null || combo.Hits < minHits)
        {
            if (comboBar.gameObject.activeSelf) comboBar.gameObject.SetActive(false);
            return;
        }

        if (!comboBar.gameObject.activeSelf) comboBar.gameObject.SetActive(true);

        Vector3 scale = comboBarInitialScale;
        scale.x = comboBarInitialScale.x * combo.RemainingRatio;
        comboBar.localScale = scale;
    }

    private void OnComboPaid(int windowPoints, float multiplier, int paid, int scoreBefore, int scoreAfter)
    {
        pendingWindowPoints = windowPoints;
        pendingMultiplier = multiplier;
        pendingPaid = paid;
        pendingScoreBefore = displayedScore;
        pendingScoreAfter = scoreAfter;

        if (scoreCounter != null) scoreCounter.Stop();
        if (scoreText != null) scoreText.text = pendingScoreBefore.ToString();

        if (windowText == null || comboText == null)
        {
            StartScoreCountUp();
            HideComboVisuals();
            return;
        }

        if (windowCounter != null) windowCounter.Stop();
        SetEffectsEnabled(false);

        comboText.gameObject.SetActive(true);
        windowText.gameObject.SetActive(true);

        if (comboRect != null)
        {
            comboRect.anchoredPosition = comboBasePos;
            comboRect.localScale = comboBaseScale;
        }
        if (windowRect != null)
        {
            windowRect.anchoredPosition = windowBasePos;
            windowRect.localScale = windowBaseScale;
        }

        windowText.text = Localization.Get(windowTextKey).Replace("{n}", windowPoints.ToString());

        payPhase = PayPhase.Merging;
        phaseTimer = 0f;
    }

    private void StartScoreCountUp()
    {
        if (scoreCounter != null)
        {
            scoreCounter.Play(pendingScoreBefore, pendingScoreAfter);
        }
        else if (scoreText != null)
        {
            scoreText.text = pendingScoreAfter.ToString();
        }
        displayedScore = pendingScoreAfter;
    }

    private void UpdatePayAnimation()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (payPhase == PayPhase.Merging)
        {
            phaseTimer += dt;
            float t = mergeDuration > 0f ? Mathf.Clamp01(phaseTimer / mergeDuration) : 1f;
            float eased = 1f - (1f - t) * (1f - t);

            Vector2 center = (comboBasePos + windowBasePos) * 0.5f;
            if (comboRect != null) comboRect.anchoredPosition = Vector2.Lerp(comboBasePos, center, eased);
            if (windowRect != null) windowRect.anchoredPosition = Vector2.Lerp(windowBasePos, center, eased);

            if (comboText != null)
            {
                Color c = comboText.color;
                c.a = Mathf.Lerp(1f, 0f, eased);
                comboText.color = c;
            }

            if (t >= 1f)
            {
                if (comboText != null) comboText.gameObject.SetActive(false);

                string mult = pendingMultiplier.ToString("0.0", CultureInfo.InvariantCulture);
                if (windowText != null)
                {
                    windowText.text = pendingWindowPoints + " x" + mult;
                }
                if (windowRect != null)
                {
                    windowRect.localScale = windowBaseScale * resultPopScale;
                }

                payPhase = PayPhase.ShowingFormula;
                phaseTimer = 0f;
            }
            return;
        }

        if (payPhase == PayPhase.ShowingFormula)
        {
            phaseTimer += dt;
            float t = formulaDuration > 0f ? Mathf.Clamp01(phaseTimer / formulaDuration) : 1f;
            if (windowRect != null)
            {
                windowRect.localScale = Vector3.Lerp(windowBaseScale * resultPopScale, windowBaseScale, t);
            }

            if (t >= 1f)
            {
                if (windowText != null)
                {
                    windowText.text = Localization.Get(windowTextKey).Replace("{n}", pendingPaid.ToString());
                }
                if (windowRect != null)
                {
                    windowRect.localScale = windowBaseScale * resultPopScale;
                }

                payPhase = PayPhase.ShowingResult;
                phaseTimer = 0f;
            }
            return;
        }

        if (payPhase == PayPhase.ShowingResult)
        {
            phaseTimer += dt;
            float t = resultDuration > 0f ? Mathf.Clamp01(phaseTimer / resultDuration) : 1f;
            if (windowRect != null)
            {
                windowRect.localScale = Vector3.Lerp(windowBaseScale * resultPopScale, windowBaseScale, t);
            }

            if (t >= 1f)
            {
                StartScoreCountUp();

                if (windowCounter != null)
                {
                    windowCounter.Play(pendingPaid, 0);
                    payPhase = PayPhase.Draining;
                }
                else
                {
                    HideComboVisuals();
                }
            }
            return;
        }

        if (payPhase == PayPhase.Draining)
        {
            if (windowCounter == null || !windowCounter.IsCounting)
            {
                HideComboVisuals();
            }
        }
    }

    private void CancelPayAnimation(bool restoreActiveCombo)
    {
        if (payPhase == PayPhase.None) return;

        if (windowCounter != null) windowCounter.Stop();
        if (scoreCounter != null && scoreCounter.IsCounting)
        {
            scoreCounter.Stop();
        }

        if (game != null)
        {
            displayedScore = game.Score;
            if (scoreText != null) scoreText.text = displayedScore.ToString();
        }

        payPhase = PayPhase.None;
        phaseTimer = 0f;
        shownWindow = -1;

        if (comboRect != null)
        {
            comboRect.anchoredPosition = comboBasePos;
            comboRect.localScale = comboBaseScale;
        }
        if (windowRect != null)
        {
            windowRect.anchoredPosition = windowBasePos;
            windowRect.localScale = windowBaseScale;
        }
        if (comboText != null)
        {
            comboText.color = comboBaseColor;
        }

        SetEffectsEnabled(true);

        if (!restoreActiveCombo)
        {
            if (comboText != null) comboText.gameObject.SetActive(false);
            if (windowText != null) windowText.gameObject.SetActive(false);
        }
    }

    private void HideComboVisuals()
    {
        CancelPayAnimation(false);
        if (comboBar != null) comboBar.gameObject.SetActive(false);
    }

    private void SetEffectsEnabled(bool enabled)
    {
        if (comboEffect != null) comboEffect.enabled = enabled;
        if (windowEffect != null) windowEffect.enabled = enabled;
    }

    private void ShowScore(int value)
    {
        if (value == 0)
        {
            if (scoreCounter != null) scoreCounter.Stop();
            displayedScore = 0;
            if (scoreText != null) scoreText.text = "0";
            return;
        }

        if (payPhase != PayPhase.None) return;
        if (combo != null && (combo.IsPaying || combo.IsActive)) return;
        if (scoreCounter != null && scoreCounter.IsCounting) return;

        if (scoreCounter != null && value != displayedScore)
        {
            scoreCounter.Play(displayedScore, value);
            displayedScore = value;
            return;
        }

        displayedScore = value;
        if (scoreText != null) scoreText.text = value.ToString();
    }

    private void ShowBalls(int value)
    {
        if (ballsText != null) ballsText.text = value.ToString();
    }

    private void ShowRound(int value)
    {
        if (roundText != null)
            roundText.text = $"{value}/{run.AmountRounds}";
    }

    private void ShowTarget(int value)
    {
        if (targetText != null) targetText.text = value.ToString();
    }

    private void ShowWallet(int value)
    {
        if (walletText != null) walletText.text = value.ToString();
    }

    private void OnRoundBegan()
    {
        HideComboVisuals();
        if (scoreCounter != null) scoreCounter.Stop();
        displayedScore = game != null ? game.Score : 0;
        if (scoreText != null) scoreText.text = displayedScore.ToString();
        HideRetireHint();
        HideStuckHint();
        ShowCombo();
        ShowPanel();
    }

    private void OnRoundEnded()
    {
        HideComboVisuals();
        HideRetireHint();
        HideStuckHint();
        HidePanel();
    }

    private void ShowRetireHint()
    {
        if (retireHint == null) return;

        if (DeviceSpriteSwitcher.IsMobile)
        {
            retireHint.text = Localization.Get(retireMobileTextKey);
        }
        else
        {
            retireHint.text = Localization.Get(retireTextKey).Replace("{key}", run.RetireKeyName);
        }

        retireHint.gameObject.SetActive(true);
    }

    private void HideRetireHint()
    {
        if (retireHint != null) retireHint.gameObject.SetActive(false);
    }

    private void ShowStuckHint(int seconds)
    {
        if (stuckHint == null) return;

        if (seconds <= 0)
        {
            stuckHint.gameObject.SetActive(false);
            return;
        }

        stuckHint.text = Localization.Get(stuckTextKey).Replace("{n}", seconds.ToString());
        stuckHint.gameObject.SetActive(true);
    }

    private void HideStuckHint()
    {
        if (stuckHint != null) stuckHint.gameObject.SetActive(false);
    }

    private void ShowCombo()
    {
        bool active = combo != null && combo.Hits >= minHits;

        if (!active)
        {
            if (payPhase == PayPhase.None)
            {
                if (comboText != null) comboText.gameObject.SetActive(false);
                if (windowText != null) windowText.gameObject.SetActive(false);
            }
            UpdateEffectsFrequency(0);
            return;
        }

        if (payPhase != PayPhase.None)
        {
            CancelPayAnimation(true);
        }

        if (comboText != null)
        {
            string multiplier = combo.Multiplier.ToString("0.0", CultureInfo.InvariantCulture);
            comboText.text = Localization.Get(comboTextKey).Replace("{n}", multiplier);
            comboText.gameObject.SetActive(true);
        }

        UpdateEffectsFrequency(combo.Hits - minHits);
        int currentPoints = recent != null ? recent.Points : 0;
        shownWindow = currentPoints;
        ShowWindow(currentPoints);
    }

    private void UpdateEffectsFrequency(int extraHits)
    {
        float freq = baseFrequency + Mathf.Max(0, extraHits) * frequencyPerHit;
        if (comboEffect != null) comboEffect.Frequency = freq;
        if (windowEffect != null) windowEffect.Frequency = freq;
    }

    private void ShowWindow(int points)
    {
        if (windowText == null || payPhase != PayPhase.None) return;

        if (combo == null || combo.Hits < minHits)
        {
            windowText.gameObject.SetActive(false);
            return;
        }

        windowText.text = Localization.Get(windowTextKey).Replace("{n}", points.ToString());
        windowText.gameObject.SetActive(true);
    }

    private void ShowPanel()
    {
        if (panel != null) panel.SetActive(true);
    }

    private void HidePanel()
    {
        if (panel != null) panel.SetActive(false);
    }
}