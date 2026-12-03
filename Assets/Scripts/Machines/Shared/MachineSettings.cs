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
    [SerializeField] private Button applyButton;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button backButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text languageText1;
    [SerializeField] private TMP_Text languageText2;
    [SerializeField] private TMP_Text saveInfoText;

    [Header("Localization keys")]
    [SerializeField] private string saveSuccessKey = "settings.save_success";
    [SerializeField] private string saveDeniedKey = "settings.need_account";
    [SerializeField] private string saveFailedKey = "settings.save_failed";

    private int lastActionFrame = -1;
    private Coroutine messageCoroutine;
    private bool applyShown;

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
        if (applyButton != null) applyButton.onClick.AddListener(OnApplyClicked);

        Localization.LanguageChanged += RefreshUI;
        Localization.PendingChanged += RefreshUI;
        SettingsData.PendingChanged += RefreshUI;
        AccountService.Changed += RefreshUI;
        AccountService.CloudSaved += OnCloudSaved;
        RefreshUI();
    }

    private void OnDestroy()
    {
        backButton.onClick.RemoveListener(OnBackClicked);
        languageButton.onClick.RemoveListener(OnLanguageClicked);
        saveButton.onClick.RemoveListener(OnSaveClicked);
        if (applyButton != null) applyButton.onClick.RemoveListener(OnApplyClicked);

        Localization.LanguageChanged -= RefreshUI;
        Localization.PendingChanged -= RefreshUI;
        SettingsData.PendingChanged -= RefreshUI;
        AccountService.Changed -= RefreshUI;
        AccountService.CloudSaved -= OnCloudSaved;
    }

    public void Open()
    {
        controller.LeaveShop(MachineSceneController.State.Settings);
        DiscardChanges();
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
        string language = Localization.ShownName;
        if (languageText1 != null) languageText1.text = language;
        if (languageText2 != null) languageText2.text = language;

        // Apply only exists while there is something to apply.
        bool pending = Localization.HasPendingLanguage || SettingsData.HasPendingVolume;
        if (applyButton != null) applyButton.gameObject.SetActive(pending);

        // The cursor can't stay on a button that just disappeared.
        if (applyShown && !pending && settingsPanel.activeInHierarchy && settingsNavigator != null)
        {
            settingsNavigator.SetActive(true);
        }

        applyShown = pending;
    }

    private void DiscardChanges()
    {
        SettingsData.DiscardVolumes();
        Localization.Discard();
    }

    private void OnLanguageClicked()
    {
        if (!CanAct()) return;

        Localization.Next();
    }

    private void OnApplyClicked()
    {
        if (!CanAct()) return;

        SettingsData.ApplyVolumes();
        Localization.Apply();
        SaveData.SaveNow();
    }

    private void OnSaveClicked()
    {
        if (!CanAct()) return;

        bool isSignedIn = AccountService.SignedIn && !AccountService.NeedsUsername;
        if (!isSignedIn)
        {
            ShowTemporaryMessage(Localization.Get(saveDeniedKey));
            return;
        }

        // The local copy is written now, the message waits for the cloud to answer.
        SaveData.SaveNow();
        AccountService.SaveToCloud();
    }

    private void OnCloudSaved(bool success)
    {
        ShowTemporaryMessage(Localization.Get(success ? saveSuccessKey : saveFailedKey));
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

        // Leaving without applying drops the change.
        DiscardChanges();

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