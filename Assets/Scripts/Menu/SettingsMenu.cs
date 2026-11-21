using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button backButton;

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MenuController>();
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

        settingsPanel.SetActive(false);
        controller.ReturnToMenu();
    }
}