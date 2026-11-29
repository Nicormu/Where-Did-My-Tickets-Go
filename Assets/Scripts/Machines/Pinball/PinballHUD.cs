using System.Globalization;
using UnityEngine;
using TMPro;

public class PinballHud : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private PinballRun run;
    [SerializeField] private ComboMeter combo;
    [SerializeField] private RecentPoints recent;
    [SerializeField] private GameObject panel;

    [Header("Texts")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text ballsText;
    [SerializeField] private TMP_Text roundText;
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private TMP_Text walletText;

    [Header("Retire hint")]
    [SerializeField] private TMP_Text retireHint;
    [SerializeField] private string retireTextKey = "hud.retire";

    [Header("Stuck hint")]
    [SerializeField] private TMP_Text stuckHint;
    [SerializeField] private string stuckTextKey = "hud.stuck";

    [Header("Combo hint")]
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private string comboTextKey = "hud.combo";

    [Header("Spinner window hint")]
    [SerializeField] private TMP_Text windowText;
    [SerializeField] private string windowTextKey = "hud.window";

    private int shownWindow;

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
        if (combo != null) combo.Changed += ShowCombo;

        ShowScore(game.Score);
        ShowBalls(game.BallsLeft);
        ShowRound(run.Round);
        ShowTarget(run.Target);
        ShowWallet(run.Wallet);
        HideRetireHint();
        HideStuckHint();
        ShowCombo();
        ShowWindow(0);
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

        if (combo != null) combo.Changed -= ShowCombo;
    }

    // The window empties with time, so it is read every frame.
    private void Update()
    {
        if (recent == null) return;

        int points = recent.Points;
        if (points == shownWindow) return;

        shownWindow = points;
        ShowWindow(points);
    }

    private void ShowScore(int value)
    {
        scoreText.text = value.ToString();
    }

    private void ShowBalls(int value)
    {
        ballsText.text = value.ToString();
    }

    private void ShowRound(int value)
    {
        if (roundText != null) roundText.text = value.ToString();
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
        HideRetireHint();
        HideStuckHint();
        ShowPanel();
    }

    private void OnRoundEnded()
    {
        HideRetireHint();
        HideStuckHint();
        HidePanel();
    }

    // The text carries a {key} marker that gets the real key name.
    private void ShowRetireHint()
    {
        if (retireHint == null) return;

        retireHint.text = Localization.Get(retireTextKey).Replace("{key}", run.RetireKeyName);
        retireHint.gameObject.SetActive(true);
    }

    private void HideRetireHint()
    {
        if (retireHint != null) retireHint.gameObject.SetActive(false);
    }

    // The text carries a {n} marker that gets the seconds left. Zero hides it.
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

    // The text carries a {n} marker that gets the multiplier. It hides when there is no combo.
    private void ShowCombo()
    {
        if (comboText == null) return;

        if (combo == null || combo.Hits <= 0)
        {
            comboText.gameObject.SetActive(false);
            return;
        }

        string multiplier = combo.Multiplier.ToString("0.#", CultureInfo.InvariantCulture);
        comboText.text = Localization.Get(comboTextKey).Replace("{n}", multiplier);
        comboText.gameObject.SetActive(true);
    }

    // The text carries a {n} marker that gets the points of the window. Zero hides it.
    private void ShowWindow(int points)
    {
        if (windowText == null) return;

        if (points <= 0)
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