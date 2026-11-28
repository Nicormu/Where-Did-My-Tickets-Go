using UnityEngine;
using TMPro;

public class PinballHud : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;
    [SerializeField] private PinballRun run;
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

    private void Start()
    {
        game.ScoreChanged += ShowScore;
        game.BallsChanged += ShowBalls;
        run.RoundChanged += ShowRound;
        run.TargetChanged += ShowTarget;
        run.WalletChanged += ShowWallet;
        run.TargetReachedEvent += ShowRetireHint;
        run.RoundBegan += OnRoundBegan;
        run.RoundEnded += OnRoundEnded;

        ShowScore(game.Score);
        ShowBalls(game.BallsLeft);
        ShowRound(run.Round);
        ShowTarget(run.Target);
        ShowWallet(run.Wallet);
        HideRetireHint();
        HidePanel();
    }

    private void OnDestroy()
    {
        if (game != null)
        {
            game.ScoreChanged -= ShowScore;
            game.BallsChanged -= ShowBalls;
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
        ShowPanel();
    }

    private void OnRoundEnded()
    {
        HideRetireHint();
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

    private void ShowPanel()
    {
        if (panel != null) panel.SetActive(true);
    }

    private void HidePanel()
    {
        if (panel != null) panel.SetActive(false);
    }
}