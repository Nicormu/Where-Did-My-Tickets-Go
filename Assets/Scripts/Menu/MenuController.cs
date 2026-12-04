using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    public enum State { Menu, Settings, Quit, Account, Sliding, Selecting, TurningOff, Thanks, Loading, Leaderboard, PublicProfile }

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
        // Coming back from a machine scene lands on the selection.
        // It waits for Update so every Start has already run.
        if (MenuEntry.Pending)
        {
            playTransition.JumpToSelection(MenuEntry.Consume());
        }

        KeepSelection();
    }

    // Enter or Space can reach a button twice in the same frame (MenuNavigator.Confirm and the EventSystem Submit).
    // Ignoring clicks in the frame where the state just changed keeps that from opening or closing a panel twice.
    public bool CanClick(State expected)
    {
        return state == expected && Time.frameCount != lastChangeFrame;
    }

    public void SetState(State newState)
    {
        state = newState;
        lastChangeFrame = Time.frameCount;
    }

    // Leaves the main menu for another state and turns its cursor off.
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

    // Clicking on an empty spot clears the selection, so the buttons would stop highlighting and blinking.
    // This gives it back to the button that belongs to the current state.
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