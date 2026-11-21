using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayTransition : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private RectTransform menuPanel;
    [SerializeField] private CanvasGroup menuPanelGroup;
    [SerializeField] private RectTransform arcadeMachine;

    [Header("Play transition")]
    [SerializeField] private float slideTime = 0.6f;
    [SerializeField] private float menuSlideDistance = 1000f;
    [SerializeField] private float machineCenterX = 0f;

    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "";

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
        if (controller == null) controller = GetComponent<MenuController>();
    }

    private void Start()
    {
        menuStartPosition = menuPanel.anchoredPosition;
        menuAwayPosition = menuStartPosition + new Vector2(-menuSlideDistance, 0f);
        machineStartPosition = arcadeMachine.anchoredPosition;
        machineCenterPosition = new Vector2(machineCenterX, machineStartPosition.y);
    }

    private void Update()
    {
        if (controller.CurrentState != MenuController.State.Sliding) return;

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

    public void Begin()
    {
        controller.LeaveMenu(MenuController.State.Sliding);
        slideTarget = 1f;
        if (menuPanelGroup != null) menuPanelGroup.blocksRaycasts = false;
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
            Debug.LogWarning("PlayTransition: Game Scene Name is empty, going back to the menu.");
            slideTarget = 0f;
            return;
        }

        controller.SetState(MenuController.State.Loading);
        SceneManager.LoadScene(gameSceneName);
    }

    private void BackToMenu()
    {
        if (menuPanelGroup != null) menuPanelGroup.blocksRaycasts = true;
        controller.ReturnToMenu();
    }
}