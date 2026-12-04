using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class LeaderboardMenu : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private PublicProfileMenu publicProfileMenu;
    [SerializeField] private GameObject panel;
    [SerializeField] private PanelFade panelFade;

    [Header("List")]
    [SerializeField] private RectTransform list;
    [SerializeField] private LeaderboardRow rowPrefab;

    [Header("Buttons")]
    [SerializeField] private Button openButton;
    [SerializeField] private Button dailyButton;
    [SerializeField] private Button weeklyButton;
    [SerializeField] private Button allTimeButton;
    [SerializeField] private Button backButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text statusText1;
    [SerializeField] private TMP_Text statusText2;

    [Header("Tabs")]
    [SerializeField] private LeaderboardService.Period startPeriod = LeaderboardService.Period.Daily;

    [Header("Localization keys")]
    [SerializeField] private string loadingKey = "leaderboard.loading";
    [SerializeField] private string unavailableKey = "leaderboard.unavailable";
    [SerializeField] private string failedKey = "leaderboard.failed";
    [SerializeField] private string emptyKey = "leaderboard.empty";

    private readonly List<LeaderboardRow> rows = new List<LeaderboardRow>();
    private LeaderboardService.Period currentPeriod;
    private bool waitingForAccount;
    private int lastActionFrame = -1;

    private void OnValidate()
    {
        if (controller == null) controller = GetComponent<MenuController>();
        if (publicProfileMenu == null) publicProfileMenu = GetComponent<PublicProfileMenu>();
        if (panelFade == null && panel != null) panelFade = panel.GetComponent<PanelFade>();
    }

    private void Start()
    {
        if (panel != null) panel.SetActive(false);

        LeaderboardService.BoardLoaded += OnBoardLoaded;
        AccountService.Changed += OnAccountChanged;

        BindButton(openButton, OnOpenClicked);
        BindButton(dailyButton, OnDailyClicked);
        BindButton(weeklyButton, OnWeeklyClicked);
        BindButton(allTimeButton, OnAllTimeClicked);
        BindButton(backButton, OnBackClicked);
    }

    private void OnDestroy()
    {
        UnbindButton(openButton, OnOpenClicked);
        UnbindButton(dailyButton, OnDailyClicked);
        UnbindButton(weeklyButton, OnWeeklyClicked);
        UnbindButton(allTimeButton, OnAllTimeClicked);
        UnbindButton(backButton, OnBackClicked);

        LeaderboardService.BoardLoaded -= OnBoardLoaded;
        AccountService.Changed -= OnAccountChanged;
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    private static void UnbindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.RemoveListener(action);
    }

    private static void SetInteractable(Button button, bool value)
    {
        if (button != null) button.interactable = value;
    }

    public void Open()
    {
        AccountService.Init();
        controller.SetState(MenuController.State.Leaderboard);
        panel.SetActive(true);
        Load(startPeriod);
        RestoreSelection();
    }

    public void RestoreSelection()
    {
        if (EventSystem.current != null && backButton != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    private bool CanAct()
    {
        if (!controller.CanClick(MenuController.State.Leaderboard)) return false;
        if (panelFade != null && panelFade.IsClosing) return false;
        if (Time.frameCount == lastActionFrame) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void Load(LeaderboardService.Period period)
    {
        currentPeriod = period;
        ClearRows();
        UpdateTabs();

        if (!AccountService.Available)
        {
            waitingForAccount = false;
            SetStatus(unavailableKey);
            return;
        }

        SetStatus(loadingKey);

        if (!AccountService.IsReady)
        {
            waitingForAccount = true;
            return;
        }

        waitingForAccount = false;
        LeaderboardService.LoadBoard(period);
    }

    private void OnAccountChanged()
    {
        if (!waitingForAccount || !AccountService.IsReady || !panel.activeInHierarchy) return;

        Load(currentPeriod);
    }

    private void OnBoardLoaded(LeaderboardService.Period period, LeaderboardService.Entry[] entries, bool ok)
    {
        if (!panel.activeInHierarchy || period != currentPeriod) return;

        if (!ok)
        {
            SetStatus(failedKey);
            return;
        }

        if (entries.Length == 0)
        {
            SetStatus(emptyKey);
            return;
        }

        SetStatus("");

        int count = Mathf.Min(entries.Length, LeaderboardService.TopCount);
        for (int i = 0; i < count; i++)
        {
            LeaderboardRow row = Instantiate(rowPrefab, list);
            row.Setup(i + 1, entries[i], OnRowClicked);
            rows.Add(row);
        }
    }

    private void ClearRows()
    {
        foreach (LeaderboardRow row in rows)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }

        rows.Clear();
    }

    private void UpdateTabs()
    {
        SetInteractable(dailyButton, currentPeriod != LeaderboardService.Period.Daily);
        SetInteractable(weeklyButton, currentPeriod != LeaderboardService.Period.Weekly);
        SetInteractable(allTimeButton, currentPeriod != LeaderboardService.Period.AllTime);
    }

    private void SetStatus(string key)
    {
        string text = string.IsNullOrEmpty(key) ? "" : Localization.Get(key);
        if (statusText1 != null) statusText1.text = text;
        if (statusText2 != null) statusText2.text = text;
    }

    private void OnOpenClicked()
    {
        if (!controller.CanClick(MenuController.State.Selecting)) return;

        Open();
    }

    private void OnDailyClicked()
    {
        if (!CanAct()) return;

        Load(LeaderboardService.Period.Daily);
        RestoreSelection();
    }

    private void OnWeeklyClicked()
    {
        if (!CanAct()) return;

        Load(LeaderboardService.Period.Weekly);
        RestoreSelection();
    }

    private void OnAllTimeClicked()
    {
        if (!CanAct()) return;

        Load(LeaderboardService.Period.AllTime);
        RestoreSelection();
    }

    private void OnRowClicked(LeaderboardService.Entry entry)
    {
        if (!CanAct()) return;

        publicProfileMenu.Open(entry.uid);
    }

    private void OnBackClicked()
    {
        if (!controller.CanClick(MenuController.State.Leaderboard)) return;

        if (panelFade == null)
        {
            panel.SetActive(false);
            ReturnToSelection();
            return;
        }

        if (panelFade.IsClosing) return;

        panelFade.FadeOut(ReturnToSelection);
    }

    private void ReturnToSelection()
    {
        controller.SetState(MenuController.State.Selecting);
    }
}