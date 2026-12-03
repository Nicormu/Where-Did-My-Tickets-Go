using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class MachineSettings : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MachineSceneController controller;
    [SerializeField] private MenuNavigator settingsNavigator;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private PanelFade panelFade;

    [Header("Buttons")]
    [SerializeField] private Button languageButton;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button backButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text languageText1;
    [SerializeField] private TMP_Text languageText2;
    [SerializeField] private TMP_Text saveInfoText;

    [Header("Localization keys")]
    [SerializeField] private string saveSuccessKey = "settings.save_success";
    [SerializeField] private string saveDeniedKey = "settings.need_account";

    private int lastActionFrame = -1;
    private Coroutine messageCoroutine;

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MachineSceneController>();
        if (panelFade == null && settingsPanel != null) panelFade = settingsPanel.GetComponent<PanelFade>();
        if (settingsNavigator == null && settingsPanel != null) settingsNavigator = settingsPanel.GetComponentInChildren<MenuNavigator>(true);
    }

    private void Start()
    {
        settingsPanel.SetActive(false);

        backButton.onClick.AddListener(OnBackClicked);
        languageButton.onClick.AddListener(OnLanguageClicked);
        saveButton.onClick.AddListener(OnSaveClicked);

        Localization.LanguageChanged += RefreshUI;
        AccountService.Changed += RefreshUI;
        RefreshUI();
    }

    private void OnDestroy()
    {
        backButton.onClick.RemoveListener(OnBackClicked);
        languageButton.onClick.RemoveListener(OnLanguageClicked);
        saveButton.onClick.RemoveListener(OnSaveClicked);

        Localization.LanguageChanged -= RefreshUI;
        AccountService.Changed -= RefreshUI;
    }

    public void Open()
    {
        controller.LeaveShop(MachineSceneController.State.Settings);
        settingsPanel.SetActive(true);
        if (saveInfoText != null) saveInfoText.text = "";
        RefreshUI();
        RestoreSelection();
    }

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

    private bool CanAct()
    {
        if (!controller.CanClick(MachineSceneController.State.Settings)) return false;
        if (panelFade != null && panelFade.IsClosing) return false;
        if (Time.frameCount == lastActionFrame) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void RefreshUI()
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

        bool isSignedIn = AccountService.SignedIn && !AccountService.NeedsUsername;
        string messageKey;

        if (isSignedIn)
        {
            SaveData.SaveNow();
            messageKey = saveSuccessKey;
        }
        else
        {
            messageKey = saveDeniedKey;
        }

        ShowTemporaryMessage(Localization.Get(messageKey));
    }

    private void ShowTemporaryMessage(string message)
    {
        if (saveInfoText == null) return;

        if (messageCoroutine != null) StopCoroutine(messageCoroutine);
        messageCoroutine = StartCoroutine(MessageRoutine(message));
    }

    private IEnumerator MessageRoutine(string message)
    {
        saveInfoText.text = message;
        yield return new WaitForSecondsRealtime(3f);
        saveInfoText.text = "";
    }

    private void OnBackClicked()
    {
        if (!controller.CanClick(MachineSceneController.State.Settings)) return;

        if (panelFade == null)
        {
            settingsPanel.SetActive(false);
            controller.ReturnToShop();
            return;
        }

        if (panelFade.IsClosing) return;

        panelFade.FadeOut(controller.ReturnToShop);
    }
}