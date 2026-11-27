using UnityEngine;

public class PlayTransition : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private MachineSelector selector;
    [SerializeField] private RectTransform menuPanel;
    [SerializeField] private CanvasGroup menuPanelGroup;
    [SerializeField] private RectTransform arcadeMachine;

    [Header("Play transition")]
    [SerializeField] private float slideTime = 0.6f;
    [SerializeField] private float menuSlideDistance = 1000f;
    [SerializeField] private float machineCenterX = 0f;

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
        if (selector == null) selector = GetComponent<MachineSelector>();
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

    // Called by the selector's Return button.
    public void Back()
    {
        controller.SetState(MenuController.State.Sliding);
        slideTarget = 0f;
    }

    // Used when coming back from a machine scene: no slide, it opens the selection on that machine.
    public void JumpToSelection(string machineId)
    {
        controller.LeaveMenu(MenuController.State.Sliding);
        if (menuPanelGroup != null) menuPanelGroup.blocksRaycasts = false;

        slideProgress = 1f;
        slideTarget = 1f;
        ApplySlide(1f);

        selector.SelectMachine(machineId);
        FinishPlaySlide();
    }

    private void ApplySlide(float progress)
    {
        float eased = progress * progress * (3f - 2f * progress);
        menuPanel.anchoredPosition = Vector2.Lerp(menuStartPosition, menuAwayPosition, eased);
        arcadeMachine.anchoredPosition = Vector2.Lerp(machineStartPosition, machineCenterPosition, eased);
    }

    private void FinishPlaySlide()
    {
        // Without machines there is nothing to pick, so it slides back to the menu.
        if (!selector.Open())
        {
            slideTarget = 0f;
            return;
        }

        controller.SetState(MenuController.State.Selecting);
    }

    private void BackToMenu()
    {
        if (menuPanelGroup != null) menuPanelGroup.blocksRaycasts = true;
        controller.ReturnToMenu();
    }
}