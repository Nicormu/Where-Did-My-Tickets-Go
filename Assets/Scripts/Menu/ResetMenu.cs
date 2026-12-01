using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ResetMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private MenuNavigator resetNavigator;
    [SerializeField] private MenuNavigator settingsNavigator;
    [SerializeField] private PanelFade dialogFade;

    [Header("Panels")]
    [SerializeField] private GameObject resetDialog;
    [SerializeField] private CanvasGroup blackCover;

    [Header("Buttons")]
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeTime = 1f;
    [SerializeField] private float blackHoldTime = 1f;

    [Header("Scenes")]
    [SerializeField] private string introSceneName = "Intro";

    private bool fading;
    private float fade;
    private float holdTimer;

    private bool DialogClosing => dialogFade != null && dialogFade.IsClosing;

    private void OnValidate()
    {
        fadeTime = Mathf.Max(0.05f, fadeTime);
        blackHoldTime = Mathf.Max(0f, blackHoldTime);
        if (controller == null) controller = GetComponent<MenuController>();
        if (dialogFade == null && resetDialog != null) dialogFade = resetDialog.GetComponent<PanelFade>();
    }

    private void Start()
    {
        resetDialog.SetActive(false);
        blackCover.gameObject.SetActive(false);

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
        if (!fading) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (fade < 1f)
        {
            fade = Mathf.MoveTowards(fade, 1f, dt / fadeTime);
            blackCover.alpha = fade;
        }
        else
        {
            holdTimer += dt;
            if (holdTimer >= blackHoldTime)
            {
                Restart();
            }
        }
    }

    public void Open()
    {
        controller.SetState(MenuController.State.ResetConfirm);
        settingsNavigator.SetActive(false);
        resetDialog.SetActive(true);

        resetNavigator.SelectIndex(1, false);
    }

    public void RestoreSelection()
    {
        resetNavigator.SelectIndex(resetNavigator.CurrentIndex, false);
    }

    private void OnNoClicked()
    {
        if (!controller.CanClick(MenuController.State.ResetConfirm)) return;

        if (dialogFade == null)
        {
            resetDialog.SetActive(false);
            BackToSettings();
            return;
        }

        if (DialogClosing) return;

        dialogFade.FadeOut(BackToSettings);
    }

    private void OnYesClicked()
    {
        if (!controller.CanClick(MenuController.State.ResetConfirm)) return;
        if (DialogClosing) return;

        controller.SetState(MenuController.State.Loading);

        fade = 0f;
        holdTimer = 0f;
        blackCover.alpha = 0f;
        blackCover.gameObject.SetActive(true);
        fading = true;
    }

    private void BackToSettings()
    {
        controller.SetState(MenuController.State.Settings);
        settingsNavigator.SetActive(true);
    }

    private void Restart()
    {
        fading = false;

        AudioVolumes.SilenceMusic();
        SaveData.ClearAll();
        Localization.Reload();
        SceneManager.LoadScene(introSceneName);
    }
}