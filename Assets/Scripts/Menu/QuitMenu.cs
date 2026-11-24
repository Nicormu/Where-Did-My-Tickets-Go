using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class QuitMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private MenuNavigator quitNavigator;
    [SerializeField] private CRTEffect crtEffect;
    [SerializeField] private PanelFade dialogFade;

    [Header("Panels")]
    [SerializeField] private GameObject quitDialog;
    [SerializeField] private GameObject thanksPanel;

    [Header("Buttons")]
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("Timing (seconds)")]
    [SerializeField] private float thanksTime = 3f;

    [Header("Scenes")]
    [SerializeField] private string introSceneName = "Intro";

    private int thanksFrame;
    private float thanksTimer;

    private bool DialogClosing => dialogFade != null && dialogFade.IsClosing;

    private void OnValidate()
    {
        thanksTime = Mathf.Max(0f, thanksTime);
        if (controller == null) controller = GetComponent<MenuController>();
        if (dialogFade == null && quitDialog != null) dialogFade = quitDialog.GetComponent<PanelFade>();
    }

    private void Start()
    {
        quitDialog.SetActive(false);
        thanksPanel.SetActive(false);

        yesButton.onClick.AddListener(OnYesClicked);
        noButton.onClick.AddListener(OnNoClicked);
    }

    private void OnDestroy()
    {
        yesButton.onClick.RemoveListener(OnYesClicked);
        noButton.onClick.RemoveListener(OnNoClicked);
    }

    private void Update()
    {
        if (controller.CurrentState != MenuController.State.Thanks) return;

        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            // The browser can't quit, so any press goes back to Intro.
            // The frame check avoids leaving with the same press that opened this screen.
            if (Time.frameCount > thanksFrame && AnyPressed())
            {
                controller.SetState(MenuController.State.Loading);
                SceneManager.LoadScene(introSceneName);
            }
            return;
        }

        // Clamped so a browser hiccup doesn't make the timer jump.
        thanksTimer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (thanksTimer >= thanksTime) QuitGame();
    }

    public void Open()
    {
        controller.LeaveMenu(MenuController.State.Quit);
        quitDialog.SetActive(true);

        // The dialog always starts on No.
        quitNavigator.SelectIndex(1, false);
    }

    public void RestoreSelection()
    {
        quitNavigator.SelectIndex(quitNavigator.CurrentIndex, false);
    }

    private void OnNoClicked()
    {
        if (!controller.CanClick(MenuController.State.Quit)) return;

        if (dialogFade == null)
        {
            quitDialog.SetActive(false);
            controller.ReturnToMenu();
            return;
        }

        // The state stays on Quit while the dialog fades, so a second press has to be ignored here.
        if (DialogClosing) return;

        dialogFade.FadeOut(controller.ReturnToMenu);
    }

    private void OnYesClicked()
    {
        if (!controller.CanClick(MenuController.State.Quit)) return;
        if (DialogClosing) return;

        controller.SetState(MenuController.State.TurningOff);

        // Everything goes quiet, the turn off included.
        AudioVolumes.Silence();

        if (dialogFade != null)
        {
            dialogFade.FadeOut();
        }
        else
        {
            quitDialog.SetActive(false);
        }

        crtEffect.PlayTurnOff(ShowThanks);
    }

    private void ShowThanks()
    {
        controller.SetState(MenuController.State.Thanks);
        thanksFrame = Time.frameCount;
        thanksTimer = 0f;
        thanksPanel.SetActive(true);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static bool AnyPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool touch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        return key || mouse || touch;
    }
}