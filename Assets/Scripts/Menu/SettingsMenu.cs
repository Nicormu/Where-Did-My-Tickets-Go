using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private PanelFade panelFade;
    [SerializeField] private Button backButton;

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MenuController>();
        if (panelFade == null && settingsPanel != null) panelFade = settingsPanel.GetComponent<PanelFade>();
    }

    private void Start()
    {
        settingsPanel.SetActive(false);
        backButton.onClick.AddListener(OnBackClicked);
    }

    private void OnDestroy()
    {
        backButton.onClick.RemoveListener(OnBackClicked);
    }

    public void Open()
    {
        controller.LeaveMenu(MenuController.State.Settings);
        settingsPanel.SetActive(true);
        RestoreSelection();
    }

    // So Enter or Space also work on Back.
    public void RestoreSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    private void OnBackClicked()
    {
        if (!controller.CanClick(MenuController.State.Settings)) return;

        if (panelFade == null)
        {
            settingsPanel.SetActive(false);
            controller.ReturnToMenu();
            return;
        }

        // The state stays on Settings while it fades, so a second press has to be ignored here.
        if (panelFade.IsClosing) return;

        panelFade.FadeOut(controller.ReturnToMenu);
    }
}