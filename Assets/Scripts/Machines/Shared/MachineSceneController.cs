using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MachineSceneController : MonoBehaviour
{
    public enum State { Shop, Settings, Achievements, Playing, Loading }

    [Header("Pieces")]
    [SerializeField] private MachineData machine;
    [SerializeField] private MenuNavigator shopNavigator;
    [SerializeField] private MachineSettings machineSettings;
    [SerializeField] private AchievementsMenu achievementsMenu;
    [SerializeField] private GameObject shopPanel;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button achievementsButton;
    [SerializeField] private Button returnButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text ticketsText;

    [Header("Scenes")]
    [SerializeField] private string menuSceneName = "Menu";

    private State state = State.Shop;
    private int lastChangeFrame = -1;

    public State CurrentState => state;
    public MachineData Machine => machine;

    // The machine's own script listens to these to start or resume its run.
    public event System.Action RunStarted;
    public event System.Action RunContinued;

    private void OnValidate()
    {
        if (machineSettings == null) machineSettings = GetComponent<MachineSettings>();
        if (achievementsMenu == null) achievementsMenu = GetComponent<AchievementsMenu>();
    }

    private void Start()
    {
        playButton.onClick.AddListener(OnPlayClicked);
        settingsButton.onClick.AddListener(OnSettingsClicked);
        returnButton.onClick.AddListener(OnReturnClicked);
        if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
        if (achievementsButton != null) achievementsButton.onClick.AddListener(OnAchievementsClicked);

        SaveData.Saved += RefreshTickets;
        RefreshTickets();
        RefreshContinue();
    }

    private void OnDestroy()
    {
        playButton.onClick.RemoveListener(OnPlayClicked);
        settingsButton.onClick.RemoveListener(OnSettingsClicked);
        returnButton.onClick.RemoveListener(OnReturnClicked);
        if (continueButton != null) continueButton.onClick.RemoveListener(OnContinueClicked);
        if (achievementsButton != null) achievementsButton.onClick.RemoveListener(OnAchievementsClicked);

        SaveData.Saved -= RefreshTickets;
    }

    private void Update()
    {
        KeepSelection();
        ReadKeyboard();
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

    // Leaves the shop for another state and turns its cursor off.
    public void LeaveShop(State newState)
    {
        SetState(newState);
        shopNavigator.SetActive(false);
    }

    public void ReturnToShop()
    {
        SetState(State.Shop);
        shopNavigator.SetActive(true);
    }

    // The machine's own script calls this when the run is over or left, and the shop comes back.
    public void EndRun()
    {
        if (state != State.Playing) return;

        shopPanel.SetActive(true);
        RefreshContinue();
        ReturnToShop();
    }

    // The Menu opens straight on the machine selection, on this machine.
    private void LoadMenu()
    {
        SetState(State.Loading);

        if (machine != null) MenuEntry.ReturnTo(machine.Id);
        else Debug.LogWarning("MachineSceneController: no machine assigned, the Menu won't know where you came from.");

        SceneManager.LoadScene(menuSceneName);
    }

    // Clicking on an empty spot clears the selection, so the buttons would stop highlighting.
    // This gives it back to the button that belongs to the current state.
    private void KeepSelection()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null) return;

        switch (state)
        {
            case State.Shop:
                shopNavigator.SelectIndex(shopNavigator.CurrentIndex, false);
                break;
            case State.Settings:
                machineSettings.RestoreSelection();
                break;
            case State.Achievements:
                if (achievementsMenu != null) achievementsMenu.RestoreSelection();
                break;
        }
    }

    private void ReadKeyboard()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || state != State.Shop) return;

        if (kb.escapeKey.wasPressedThisFrame) OnReturnClicked();
    }

    private void RefreshTickets()
    {
        ticketsText.text = SaveData.Tickets.ToString();
    }

    // Continue stays hidden until there is a saved run, so the cursor can't land on it.
    private void RefreshContinue()
    {
        if (continueButton == null) return;

        continueButton.gameObject.SetActive(machine != null && RunSave.Has(machine.Id));
    }

    private void OnPlayClicked()
    {
        if (!CanClick(State.Shop)) return;

        LeaveShop(State.Playing);
        shopPanel.SetActive(false);
        if (RunStarted != null) RunStarted();
    }

    private void OnContinueClicked()
    {
        if (!CanClick(State.Shop)) return;

        LeaveShop(State.Playing);
        shopPanel.SetActive(false);
        if (RunContinued != null) RunContinued();
    }

    private void OnSettingsClicked()
    {
        if (!CanClick(State.Shop)) return;

        machineSettings.Open();
    }

    private void OnAchievementsClicked()
    {
        if (!CanClick(State.Shop) || achievementsMenu == null) return;

        achievementsMenu.Open();
    }

    private void OnReturnClicked()
    {
        if (!CanClick(State.Shop)) return;

        LoadMenu();
    }
}