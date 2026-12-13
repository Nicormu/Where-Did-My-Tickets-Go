using UnityEngine;

// Tells the player they can retire, every time a round target is reached.
public class RetireDialogue : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballRun run;
    [SerializeField] private PinballGame game;
    [SerializeField] private DialogueBox box;

    [Header("Dialogue")]
    [SerializeField] private Sprite portrait;
    [SerializeField] private string nameKey = "";
    [SerializeField] private string textKey = "tutorial.retire";
    [SerializeField] private string mobileTextKey = "tutorial.retire.mobile";

    [Header("Timing (seconds)")]
    [SerializeField] private float holdTime = 3f;
    [SerializeField] private float fadeTime = 0.5f;

    private bool showing;
    private float timer;

    private bool BallInPlay => game.Ball != null && game.Ball.Body.simulated;

    private void OnValidate()
    {
        holdTime = Mathf.Max(0f, holdTime);
        fadeTime = Mathf.Max(0.01f, fadeTime);
    }

    private void Start()
    {
        box.Hide();
        run.TargetReachedEvent += Show;
    }

    private void OnDestroy()
    {
        if (run != null) run.TargetReachedEvent -= Show;
    }

    private void Update()
    {
        if (!showing) return;

        // The round is over or about to be.
        if (!BallInPlay)
        {
            Close();
            return;
        }

        if (box.IsTyping) return;

        // Clamped so a browser hiccup doesn't skip the text.
        timer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (timer < holdTime) return;

        float fade = (timer - holdTime) / fadeTime;
        box.SetAlpha(1f - fade);
        if (fade >= 1f) Close();
    }

    private void Show()
    {
        if (!BallInPlay) return;

        showing = true;
        timer = 0f;

        box.SetAtTop(true);
        box.Show(portrait, nameKey, DeviceSpriteSwitcher.IsMobile ? mobileTextKey : textKey);
    }

    private void Close()
    {
        showing = false;
        box.Hide();
    }
}