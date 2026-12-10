using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MachineSceneController : MonoBehaviour
{
    public enum State { Shop, Settings, Achievements, Playing, Loading, Tutorial }

    [Header("Pieces")]
    [SerializeField] private MachineData machine;
    [SerializeField] private MenuNavigator shopNavigator;
    [SerializeField] private MachineSettings machineSettings;
    [SerializeField] private AchievementsMenu achievementsMenu;
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private PanelFade shopFade;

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

    public event System.Action RunStarted;
    public event System.Action RunContinued;

    private void OnValidate()
    {
        if (machineSettings == null) machineSettings = GetComponent<MachineSettings>();
        if (achievementsMenu == null) achievementsMenu = GetComponent<AchievementsMenu>();
        if (shopFade == null && shopPanel != null) shopFade = shopPanel.GetComponent<PanelFade>();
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

    public bool CanClick(State expected)
    {
        return state == expected && Time.frameCount != lastChangeFrame;
    }

    public void SetState(State newState)
    {
        state = newState;
        lastChangeFrame = Time.frameCount;
    }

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

    public void EndRun()
    {
        if (state != State.Playing) return;

        // If it was still fading out, it starts over so it fades back in instead of closing.
        if (shopFade != null && shopFade.IsClosing) shopPanel.SetActive(false);
        shopPanel.SetActive(true);

        RefreshContinue();
        ReturnToShop();
    }

    private void LoadMenu()
    {
        SetState(State.Loading);

        if (machine != null) MenuEntry.ReturnTo(machine.Id);
        else Debug.LogWarning("MachineSceneController: no machine assigned, the Menu won't know where you came from.");

        SceneManager.LoadScene(menuSceneName);
    }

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

        // The round shop starts fading in now, so this panel fades out at the same time
        // and the empty table never shows on its own.
        if (RunContinued != null) RunContinued();

        if (shopFade != null) shopFade.FadeOut();
        else shopPanel.SetActive(false);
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