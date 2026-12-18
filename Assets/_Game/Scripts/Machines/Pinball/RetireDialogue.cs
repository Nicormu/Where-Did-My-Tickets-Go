using UnityEngine;

// Tells the player they can retire, every time a round target is reached.
// It stays on screen until they do, or until the round is over.
public class RetireDialogue : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballRun run;
    [SerializeField] private PinballGame game;
    [SerializeField] private DialogueBox box;
    [SerializeField] private SlideFromTop slide;

    [Header("Dialogue")]
    [SerializeField] private Sprite portrait;
    [SerializeField] private string nameKey = "";
    [SerializeField] private string textKey = "tutorial.retire";
    [SerializeField] private string mobileTextKey = "tutorial.retire.mobile";

    private bool showing;
    private bool leaving;

    private bool BallInPlay => game.Ball != null && game.Ball.Body.simulated;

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
        if (!showing || leaving) return;

        // Retired or ball lost.
        if (!BallInPlay) Leave();
    }

    private void Show()
    {
        if (!BallInPlay) return;

        showing = true;
        leaving = false;

        box.Show(portrait, nameKey, DeviceSpriteSwitcher.IsMobile ? mobileTextKey : textKey,
            keyName: run.RetireKeyName);
        slide.In();
    }

    private void Leave()
    {
        leaving = true;
        slide.Out(Close);
    }

    private void Close()
    {
        showing = false;
        leaving = false;
        box.Hide();
    }
}