using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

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

    private float thanksTimer;

#if UNITY_WEBGL && !UNITY_EDITOR
    // Defined in Plugins/WebGL/BrowserQuit.jslib.
    [DllImport("__Internal")]
    private static extern void BrowserQuit();
#endif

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

        // Only the music goes quiet, the turn off effects still play.
        AudioVolumes.SilenceMusic();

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
        thanksTimer = 0f;
        thanksPanel.SetActive(true);
    }

    private void QuitGame()
    {
        // Leaves the Thanks state so this only runs once.
        controller.SetState(MenuController.State.Loading);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        // Application.Quit does nothing in the browser, so the page shuts Unity down.
        BrowserQuit();
#else
        Application.Quit();
#endif
    }
}