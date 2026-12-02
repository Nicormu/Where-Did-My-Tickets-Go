using UnityEngine;

public class PinballMusic : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballRun run;

    private void OnValidate()
    {
        if (run == null) run = GetComponent<PinballRun>();
    }

    private void Start()
    {
        run.RoundBegan += OnRoundBegan;
        run.RoundEnded += OnRoundEnded;
    }

    private void OnDestroy()
    {
        if (run == null) return;

        run.RoundBegan -= OnRoundBegan;
        run.RoundEnded -= OnRoundEnded;
    }

    private void OnRoundBegan()
    {
        MusicPlayer.SetMood(MusicPlayer.Mood.Energetic);
    }

    // The shop, the summary and the machine menu all come after this, so they get the calm music.
    private void OnRoundEnded()
    {
        MusicPlayer.SetMood(MusicPlayer.Mood.Calm);
    }
}