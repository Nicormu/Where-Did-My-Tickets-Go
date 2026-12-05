using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    public enum State { Menu, Settings, Quit, Account, Sliding, Selecting, TurningOff, Thanks, Loading, Leaderboard, PublicProfile, Tutorial }

    [Header("Pieces")]
    [SerializeField] private MenuNavigator mainNavigator;
    [SerializeField] private PlayTransition playTransition;
    [SerializeField] private MachineSelector machineSelector;
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private AccountMenu accountMenu;
    [SerializeField] private LeaderboardMenu leaderboardMenu;
    [SerializeField] private PublicProfileMenu publicProfileMenu;
    [SerializeField] private QuitMenu quitMenu;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button exitButton;

    private State state = State.Menu;
    private int lastChangeFrame = -1;

    public State CurrentState => state;

    private void OnValidate()
    {
        if (playTransition == null) playTransition = GetComponent<PlayTransition>();
        if (machineSelector == null) machineSelector = GetComponent<MachineSelector>();
        if (settingsMenu == null) settingsMenu = GetComponent<SettingsMenu>();
        if (accountMenu == null) accountMenu = GetComponent<AccountMenu>();
        if (leaderboardMenu == null) leaderboardMenu = GetComponent<LeaderboardMenu>();
        if (publicProfileMenu == null) publicProfileMenu = GetComponent<PublicProfileMenu>();
        if (quitMenu == null) quitMenu = GetComponent<QuitMenu>();
    }

    private void Start()
    {
        playButton.onClick.AddListener(OnPlayClicked);
        settingsButton.onClick.AddListener(OnSettingsClicked);
        exitButton.onClick.AddListener(OnExitClicked);
    }

    private void OnDestroy()
    {
        playButton.onClick.RemoveListener(OnPlayClicked);
        settingsButton.onClick.RemoveListener(OnSettingsClicked);
        exitButton.onClick.RemoveListener(OnExitClicked);
    }

    private void Update()
    {
        if (MenuEntry.Pending)
        {
            playTransition.JumpToSelection(MenuEntry.Consume());
        }

        KeepSelection();
    }

    public bool CanClick(State expected)
    {
        return state == expected && Time.frameCount != lastChangeFrame;
    }

    public void SetState(State newState)
    {
        state = newState;
        lastChangeFrame = Time.frameCount;
    }

    public void LeaveMenu(State newState)
    {
        SetState(newState);
        mainNavigator.SetActive(false);
    }

    public void ReturnToMenu()
    {
        SetState(State.Menu);
        mainNavigator.SetActive(true);
    }

    private void KeepSelection()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null) return;

        switch (state)
        {
            case State.Menu:
                mainNavigator.SelectIndex(mainNavigator.CurrentIndex, false);
                break;
            case State.Settings:
                settingsMenu.RestoreSelection();
                break;
            case State.Account:
                accountMenu.RestoreSelection();
                break;
            case State.Leaderboard:
                leaderboardMenu.RestoreSelection();
                break;
            case State.PublicProfile:
                publicProfileMenu.RestoreSelection();
                break;
            case State.Selecting:
                machineSelector.RestoreSelection();
                break;
            case State.Quit:
                quitMenu.RestoreSelection();
                break;
        }
    }

    private void OnPlayClicked()
    {
        if (!CanClick(State.Menu)) return;

        playTransition.Begin();
    }

    private void OnSettingsClicked()
    {
        if (!CanClick(State.Menu)) return;

        settingsMenu.Open();
    }

    private void OnExitClicked()
    {
        if (!CanClick(State.Menu)) return;

        quitMenu.Open();
    }
}