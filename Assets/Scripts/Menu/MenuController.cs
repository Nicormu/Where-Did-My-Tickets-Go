using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class MenuController : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuNavigator mainNavigator;
    [SerializeField] private MenuNavigator quitNavigator;
    [SerializeField] private CRTEffect crtEffect;
    [SerializeField] private RectTransform menuPanel;
    [SerializeField] private CanvasGroup menuPanelGroup;
    [SerializeField] private RectTransform arcadeMachine;

    [Header("Panels")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject quitDialog;
    [SerializeField] private GameObject thanksPanel;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("Play transition")]
    [SerializeField] private float slideTime = 0.6f;
    [SerializeField] private float menuSlideDistance = 1000f;
    [SerializeField] private float machineCenterX = 0f;

    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "";
    [SerializeField] private string introSceneName = "Intro";

    private enum State { Menu, Settings, Quit, Sliding, TurningOff, Thanks, Loading }

    private State state = State.Menu;
    private int lastChangeFrame = -1;
    private int thanksFrame;

    private float slideProgress;
    private float slideTarget;
    private Vector2 menuStartPosition;
    private Vector2 menuAwayPosition;
    private Vector2 machineStartPosition;
    private Vector2 machineCenterPosition;

    private void OnValidate()
    {
        slideTime = Mathf.Max(0.01f, slideTime);
        menuSlideDistance = Mathf.Max(0f, menuSlideDistance);
    }

    private void Start()
    {
        menuStartPosition = menuPanel.anchoredPosition;
        menuAwayPosition = menuStartPosition + new Vector2(-menuSlideDistance, 0f);
        machineStartPosition = arcadeMachine.anchoredPosition;
        machineCenterPosition = new Vector2(machineCenterX, machineStartPosition.y);

        settingsPanel.SetActive(false);
        quitDialog.SetActive(false);
        thanksPanel.SetActive(false);

        playButton.onClick.AddListener(OnPlayClicked);
        settingsButton.onClick.AddListener(OnSettingsClicked);
        exitButton.onClick.AddListener(OnExitClicked);
        backButton.onClick.AddListener(OnBackClicked);
        yesButton.onClick.AddListener(OnYesClicked);
        noButton.onClick.AddListener(OnNoClicked);
    }

    private void OnDestroy()
    {
        playButton.onClick.RemoveListener(OnPlayClicked);
        settingsButton.onClick.RemoveListener(OnSettingsClicked);
        exitButton.onClick.RemoveListener(OnExitClicked);
        backButton.onClick.RemoveListener(OnBackClicked);
        yesButton.onClick.RemoveListener(OnYesClicked);
        noButton.onClick.RemoveListener(OnNoClicked);
    }

    private void Update()
    {
        if (state == State.Sliding)
        {
            UpdateSlide();
        }
        else if (state == State.Thanks && Time.frameCount > thanksFrame && AnyPressed())
        {
            // The frame check avoids leaving with the same press that opened this screen.
            SetState(State.Loading);
            SceneManager.LoadScene(introSceneName);
        }
        else
        {
            KeepSelection();
        }
    }

    // Clicking on an empty spot clears the selection, so the buttons would stop highlighting and blinking.
    // This gives it back to the button that belongs to the current state.
    private void KeepSelection()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null) return;

        switch (state)
        {
            case State.Menu:
                mainNavigator.SelectIndex(mainNavigator.CurrentIndex, false);
                break;
            case State.Settings:
                EventSystem.current.SetSelectedGameObject(backButton.gameObject);
                break;
            case State.Quit:
                quitNavigator.SelectIndex(quitNavigator.CurrentIndex, false);
                break;
        }
    }

    // Enter or Space can reach a button twice in the same frame (MenuNavigator.Confirm and the EventSystem Submit).
    // Ignoring clicks in the frame where the state just changed keeps that from opening or closing a panel twice.
    private bool CanClick(State expected)
    {
        return state == expected && Time.frameCount != lastChangeFrame;
    }

    private void SetState(State newState)
    {
        state = newState;
        lastChangeFrame = Time.frameCount;
    }

    private void OnPlayClicked()
    {
        if (!CanClick(State.Menu)) return;

        SetState(State.Sliding);
        slideTarget = 1f;
        mainNavigator.SetActive(false);
        if (menuPanelGroup != null) menuPanelGroup.blocksRaycasts = false;
    }

    private void OnSettingsClicked()
    {
        if (!CanClick(State.Menu)) return;

        SetState(State.Settings);
        mainNavigator.SetActive(false);
        settingsPanel.SetActive(true);

        // So Enter or Space also work on Back.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    private void OnBackClicked()
    {
        if (!CanClick(State.Settings)) return;

        SetState(State.Menu);
        settingsPanel.SetActive(false);
        mainNavigator.SetActive(true);
    }

    private void OnExitClicked()
    {
        if (!CanClick(State.Menu)) return;

        SetState(State.Quit);
        mainNavigator.SetActive(false);
        quitDialog.SetActive(true);

        // The dialog always starts on No.
        quitNavigator.SelectIndex(1, false);
    }

    private void OnNoClicked()
    {
        if (!CanClick(State.Quit)) return;

        SetState(State.Menu);
        quitDialog.SetActive(false);
        mainNavigator.SetActive(true);
    }

    private void OnYesClicked()
    {
        if (!CanClick(State.Quit)) return;

        SetState(State.TurningOff);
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
        SetState(State.Thanks);
        thanksFrame = Time.frameCount;
        thanksPanel.SetActive(true);
    }

    private void UpdateSlide()
    {
        // Clamped so a browser hiccup doesn't make the slide jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        slideProgress = Mathf.MoveTowards(slideProgress, slideTarget, dt / slideTime);
        ApplySlide(slideProgress);

        if (!Mathf.Approximately(slideProgress, slideTarget)) return;

        if (slideTarget > 0f)
        {
            FinishPlaySlide();
        }
        else
        {
            BackToMenu();
        }
    }

    private void ApplySlide(float progress)
    {
        float eased = progress * progress * (3f - 2f * progress);
        menuPanel.anchoredPosition = Vector2.Lerp(menuStartPosition, menuAwayPosition, eased);
        arcadeMachine.anchoredPosition = Vector2.Lerp(machineStartPosition, machineCenterPosition, eased);
    }

    private void FinishPlaySlide()
    {
        if (string.IsNullOrEmpty(gameSceneName))
        {
            Debug.LogWarning("MenuController: Game Scene Name is empty, going back to the menu.");
            slideTarget = 0f;
            return;
        }

        SetState(State.Loading);
        SceneManager.LoadScene(gameSceneName);
    }

    private void BackToMenu()
    {
        SetState(State.Menu);
        if (menuPanelGroup != null) menuPanelGroup.blocksRaycasts = true;
        mainNavigator.SetActive(true);
    }

    private static bool AnyPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool touch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        return key || mouse || touch;
    }
}