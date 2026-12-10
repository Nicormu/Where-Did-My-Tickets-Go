using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class PublicProfileMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private LeaderboardMenu leaderboardMenu;
    [SerializeField] private ProfileView profileView;
    [SerializeField] private GameObject panel;
    [SerializeField] private PanelFade panelFade;

    [Header("Buttons")]
    [SerializeField] private Button backButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text statusText1;
    [SerializeField] private TMP_Text statusText2;

    [Header("Localization keys")]
    [SerializeField] private string loadingKey = "profile.loading";
    [SerializeField] private string failedKey = "profile.failed";

    private string requestedUid = "";

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MenuController>();
        if (leaderboardMenu == null) leaderboardMenu = GetComponent<LeaderboardMenu>();
        if (panelFade == null && panel != null) panelFade = panel.GetComponent<PanelFade>();
    }

    private void Start()
    {
        if (panel != null) panel.SetActive(false);

        LeaderboardService.ProfileLoaded += OnProfileLoaded;
        backButton.onClick.AddListener(OnBackClicked);
    }

    private void OnDestroy()
    {
        LeaderboardService.ProfileLoaded -= OnProfileLoaded;
        backButton.onClick.RemoveListener(OnBackClicked);
    }

    public void Open(string uid)
    {
        controller.SetState(MenuController.State.PublicProfile);

        requestedUid = uid;
        profileView.gameObject.SetActive(false);
        SetStatus(loadingKey);
        panel.SetActive(true);
        RestoreSelection();

        LeaderboardService.LoadProfile(uid);
    }

    public void RestoreSelection()
    {
        if (EventSystem.current != null && backButton != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    private void OnProfileLoaded(string uid, ProfileData profile)
    {
        if (!panel.activeInHierarchy || uid != requestedUid) return;

        if (profile == null)
        {
            SetStatus(failedKey);
            return;
        }

        SetStatus("");
        profileView.gameObject.SetActive(true);
        profileView.Show(profile);
    }

    private void SetStatus(string key)
    {
        string text = string.IsNullOrEmpty(key) ? "" : Localization.Get(key);
        if (statusText1 != null) statusText1.text = text;
        if (statusText2 != null) statusText2.text = text;
    }

    private void OnBackClicked()
    {
        if (!controller.CanClick(MenuController.State.PublicProfile)) return;

        if (panelFade == null)
        {
            panel.SetActive(false);
            BackToLeaderboard();
            return;
        }

        if (panelFade.IsClosing) return;

        panelFade.FadeOut(BackToLeaderboard);
    }

    private void BackToLeaderboard()
    {
        // An answer that arrives later is ignored.
        requestedUid = "";

        controller.SetState(MenuController.State.Leaderboard);
        leaderboardMenu.RestoreSelection();
    }
}