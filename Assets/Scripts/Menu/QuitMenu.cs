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

    [Header("Panels")]
    [SerializeField] private GameObject quitDialog;
    [SerializeField] private GameObject thanksPanel;

    [Header("Buttons")]
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("Scenes")]
    [SerializeField] private string introSceneName = "Intro";

    private int thanksFrame;

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MenuController>();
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

        // The frame check avoids leaving with the same press that opened this screen.
        if (Time.frameCount > thanksFrame && AnyPressed())
        {
            controller.SetState(MenuController.State.Loading);
            SceneManager.LoadScene(introSceneName);
        }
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

        quitDialog.SetActive(false);
        controller.ReturnToMenu();
    }

    private void OnYesClicked()
    {
        if (!controller.CanClick(MenuController.State.Quit)) return;

        controller.SetState(MenuController.State.TurningOff);
        quitDialog.SetActive(false);
        crtEffect.PlayTurnOff(OnTurnOffFinished);
    }

    private void OnTurnOffFinished()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        // Application.Quit does nothing in the browser, so the game ends on a black screen instead.
        ShowThanks();
#else
        Application.Quit();
#endif
    }

    private void ShowThanks()
    {
        controller.SetState(MenuController.State.Thanks);
        thanksFrame = Time.frameCount;
        thanksPanel.SetActive(true);
    }

    private static bool AnyPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool touch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        return key || mouse || touch;
    }
}