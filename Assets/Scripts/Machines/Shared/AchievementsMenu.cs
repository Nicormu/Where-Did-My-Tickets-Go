using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class AchievementsMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MachineSceneController controller;
    [SerializeField] private MenuNavigator navigator;
    [SerializeField] private GameObject panel;
    [SerializeField] private PanelFade panelFade;
    [SerializeField] private ScrollRect scroll;

    [Header("List")]
    [SerializeField] private RectTransform list;
    [SerializeField] private AchievementRow rowPrefab;
    [SerializeField] private AchievementData[] achievements;

    [Header("Buttons")]
    [SerializeField] private Button backButton;

    private readonly List<AchievementRow> rows = new List<AchievementRow>();

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MachineSceneController>();
        if (panelFade == null && panel != null) panelFade = panel.GetComponent<PanelFade>();
        if (navigator == null && panel != null) navigator = panel.GetComponentInChildren<MenuNavigator>(true);
        if (scroll == null && panel != null) scroll = panel.GetComponentInChildren<ScrollRect>(true);
    }

    private void Start()
    {
        panel.SetActive(false);
        BuildRows();

        backButton.onClick.AddListener(OnBackClicked);
    }

    private void OnDestroy()
    {
        backButton.onClick.RemoveListener(OnBackClicked);
    }

    private void Update()
    {
        if (controller.CurrentState != MachineSceneController.State.Achievements) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) OnBackClicked();
    }

    private void BuildRows()
    {
        if (achievements == null) return;

        foreach (AchievementData achievement in achievements)
        {
            if (achievement == null) continue;

            AchievementRow row = Instantiate(rowPrefab, list);
            row.Setup(achievement);
            rows.Add(row);
        }
    }

    public void Open()
    {
        controller.LeaveShop(MachineSceneController.State.Achievements);

        // Locked, unlocked and language can all change between visits.
        foreach (AchievementRow row in rows) row.Refresh();

        panel.SetActive(true);

        if (scroll != null)
        {
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;
        }

        RestoreSelection();
    }

    // So Enter or Space also work on the Back button.
    public void RestoreSelection()
    {
        if (navigator != null)
        {
            navigator.SelectIndex(navigator.CurrentIndex, false);
            return;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    private void OnBackClicked()
    {
        if (!controller.CanClick(MachineSceneController.State.Achievements)) return;

        if (panelFade == null)
        {
            panel.SetActive(false);
            controller.ReturnToShop();
            return;
        }

        if (panelFade.IsClosing) return;

        panelFade.FadeOut(controller.ReturnToShop);
    }
}