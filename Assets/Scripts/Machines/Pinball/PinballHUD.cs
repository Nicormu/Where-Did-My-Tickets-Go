using UnityEngine;
using TMPro;

public class PinballHud : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballGame game;

    [Header("Texts")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text ballsText;

    private void Start()
    {
        game.ScoreChanged += ShowScore;
        game.BallsChanged += ShowBalls;

        ShowScore(game.Score);
        ShowBalls(game.BallsLeft);
    }

    private void OnDestroy()
    {
        if (game == null) return;

        game.ScoreChanged -= ShowScore;
        game.BallsChanged -= ShowBalls;
    }

    private void ShowScore(int value)
    {
        scoreText.text = value.ToString();
    }

    private void ShowBalls(int value)
    {
        ballsText.text = value.ToString();
    }
}