using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class SettingsMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private ResetMenu resetMenu;
    [SerializeField] private MenuNavigator settingsNavigator;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private PanelFade panelFade;

    [Header("Buttons")]
    [SerializeField] private Button languageButton;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button backButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text languageText1;
    [SerializeField] private TMP_Text languageText2;

    private int lastActionFrame = -1;

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MenuController>();
        if (resetMenu == null) resetMenu = GetComponent<ResetMenu>();
        if (panelFade == null && settingsPanel != null) panelFade = settingsPanel.GetComponent<PanelFade>();
        if (settingsNavigator == null && settingsPanel != null) settingsNavigator = settingsPanel.GetComponentInChildren<MenuNavigator>(true);
    }

    private void Start()
    {
        settingsPanel.SetActive(false);

        backButton.onClick.AddListener(OnBackClicked);
        languageButton.onClick.AddListener(OnLanguageClicked);
        saveButton.onClick.AddListener(OnSaveClicked);
        resetButton.onClick.AddListener(OnResetClicked);

        Localization.LanguageChanged += RefreshLanguageName;
        RefreshLanguageName();
    }

    private void OnDestroy()
    {
        backButton.onClick.RemoveListener(OnBackClicked);
        languageButton.onClick.RemoveListener(OnLanguageClicked);
        saveButton.onClick.RemoveListener(OnSaveClicked);
        resetButton.onClick.RemoveListener(OnResetClicked);

        Localization.LanguageChanged -= RefreshLanguageName;
    }

    public void Open()
    {
        controller.LeaveMenu(MenuController.State.Settings);
        settingsPanel.SetActive(true);
        RestoreSelection();
    }

    // So Enter or Space also work on the buttons.
    public void RestoreSelection()
    {
        if (settingsNavigator != null)
        {
            settingsNavigator.SelectIndex(settingsNavigator.CurrentIndex, false);
            return;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    // Enter can reach a button twice in the same frame (MenuNavigator.Confirm and the EventSystem Submit).
    // Language would flip twice and end up where it started, so only the first action of a frame counts.
    private bool CanAct()
    {
        if (!controller.CanClick(MenuController.State.Settings)) return false;
        if (panelFade != null && panelFade.IsClosing) return false;
        if (Time.frameCount == lastActionFrame) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void RefreshLanguageName()
    {
        if (languageText1 != null) languageText1.text = Localization.CurrentName;
        if (languageText2 != null) languageText2.text = Localization.CurrentName;
    }

    private void OnLanguageClicked()
    {
        if (!CanAct()) return;

        Localization.Next();
    }

    private void OnSaveClicked()
    {
        if (!CanAct()) return;

        SaveData.SaveNow();
    }

    private void OnResetClicked()
    {
        if (!CanAct()) return;

        resetMenu.Open();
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

        if (panelFade.IsClosing) return;

        panelFade.FadeOut(controller.ReturnToMenu);
    }
}