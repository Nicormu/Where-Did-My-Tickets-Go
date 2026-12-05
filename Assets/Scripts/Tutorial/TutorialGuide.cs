using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Plays the first-time tutorial. The same script goes in the Menu scene and in each machine scene:
// in the Menu assign Menu and Selector, in a machine scene assign Machine Scene.
public class TutorialGuide : MonoBehaviour
{
    // Off: nothing on screen. Talking: the character speaks and the game waits for Continue.
    // Acting: the player does the real action while the spotlight points at it.
    private enum Phase { Off, Talking, Acting }

    [Header("Pieces")]
    [SerializeField] private TutorialData data;
    [SerializeField] private TutorialSpotlight spotlight;
    [SerializeField] private GameObject panel;
    [SerializeField] private Image portraitImage;

    [Header("Menu scene")]
    [SerializeField] private MenuController menu;
    [SerializeField] private MachineSelector selector;

    [Header("Machine scene")]
    [SerializeField] private MachineSceneController machineScene;

    [Header("Machine to buy")]
    [SerializeField] private MachineData machine;

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button skipButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text nameText1;
    [SerializeField] private TMP_Text nameText2;
    [SerializeField] private TMP_Text bodyText1;
    [SerializeField] private TMP_Text bodyText2;

    private Phase phase = Phase.Off;
    private int index;
    private bool spotlightOn;
    private string warnedTarget = "";
    private int lastActionFrame = -1;
    private int openedFrame = -1;

    private void OnValidate()
    {
        if (spotlight == null) spotlight = GetComponentInChildren<TutorialSpotlight>(true);
    }

    private void Start()
    {
        HideUi();

        if (data == null || data.Count == 0 || TutorialSave.Done)
        {
            enabled = false;
            return;
        }

        if (menu == null && machineScene == null)
        {
            Debug.LogWarning("TutorialGuide: assign the Menu or the Machine Scene.");
            enabled = false;
            return;
        }

        index = TutorialSave.Step;
        if (index >= data.Count)
        {
            TutorialSave.Finish();
            enabled = false;
            return;
        }

        continueButton.onClick.AddListener(OnContinueClicked);
        skipButton.onClick.AddListener(OnSkipClicked);
    }

    private void OnDestroy()
    {
        continueButton.onClick.RemoveListener(OnContinueClicked);
        skipButton.onClick.RemoveListener(OnSkipClicked);
    }

    private void Update()
    {
        if (phase == Phase.Talking)
        {
            ReadContinueKey();
            return;
        }

        TutorialData.Step step = data.Get(index);

        if (phase == Phase.Acting)
        {
            if (IsDone(step.finish))
            {
                Advance();
                return;
            }

            // The player left the place of this step, so it waits until they are back.
            if (CurrentPlace() != step.place)
            {
                phase = Phase.Off;
                HideUi();
            }

            return;
        }

        if (CurrentPlace() == step.place) Open();
    }

    // Runs after the navigators, so what the player moved this frame is put back on the target.
    private void LateUpdate()
    {
        if (phase != Phase.Acting) return;

        TutorialData.Step step = data.Get(index);
        if (!spotlightOn) ShowSpotlight(step, true);

        TutorialTarget target = TutorialTarget.Find(step.targetId);
        if (target == null) return;

        if (target.Navigator != null)
        {
            if (target.Navigator.CurrentIndex != target.MenuIndex) target.Navigator.SelectIndex(target.MenuIndex, false);
            return;
        }

        if (EventSystem.current != null && target.Control != null
            && EventSystem.current.currentSelectedGameObject != target.gameObject)
        {
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }
    }

    private TutorialData.Place? CurrentPlace()
    {
        if (menu != null)
        {
            switch (menu.CurrentState)
            {
                case MenuController.State.Menu: return TutorialData.Place.Menu;
                case MenuController.State.Selecting: return TutorialData.Place.Selector;
                default: return null;
            }
        }

        if (machineScene != null && machineScene.CurrentState == MachineSceneController.State.Shop)
        {
            return TutorialData.Place.Machine;
        }

        return null;
    }

    private bool IsDone(TutorialData.Finish finish)
    {
        switch (finish)
        {
            case TutorialData.Finish.PlayPressed:
                return menu != null && menu.CurrentState == MenuController.State.Sliding;
            case TutorialData.Finish.MachineBought:
                return machine != null && SaveData.IsUnlocked(machine);
            case TutorialData.Finish.MachineChosen:
                return menu != null && menu.CurrentState == MenuController.State.Loading;
            case TutorialData.Finish.RunStarted:
                return machineScene != null && machineScene.CurrentState == MachineSceneController.State.Playing;
            default:
                return false;
        }
    }

    private void Open()
    {
        TutorialData.Step step = data.Get(index);

        // A step whose goal is already met is skipped, like buying a machine the player already owns.
        if (step.finish != TutorialData.Finish.Click && IsDone(step.finish))
        {
            Advance();
            return;
        }

        bool talking = step.finish == TutorialData.Finish.Click;
        openedFrame = Time.frameCount;

        ShowTexts(step);
        panel.SetActive(true);
        continueButton.gameObject.SetActive(talking);

        if (talking)
        {
            Hold(step.place);
            phase = Phase.Talking;
        }
        else
        {
            phase = Phase.Acting;
        }

        ShowSpotlight(step, !talking);
    }

    private void Advance()
    {
        TutorialData.Step done = data.Get(index);
        if (phase == Phase.Talking) Release(done.place);
        phase = Phase.Off;

        index++;
        if (index >= data.Count)
        {
            Finish();
            return;
        }

        TutorialSave.SetStep(index);

        // Same place: it goes straight to the next step, so the normal screen never flashes in between.
        if (CurrentPlace() == data.Get(index).place) Open();
        else HideUi();
    }

    private void Finish()
    {
        TutorialSave.Finish();
        HideUi();
        enabled = false;
    }

    private void ShowTexts(TutorialData.Step step)
    {
        string title = Localization.Get(step.nameKey);
        string body = Localization.Get(step.textKey);

        SetText(nameText1, title);
        SetText(nameText2, title);
        SetText(bodyText1, body);
        SetText(bodyText2, body);

        if (portraitImage != null)
        {
            portraitImage.sprite = step.portrait;
            portraitImage.enabled = step.portrait != null;
        }
    }

    private void ShowSpotlight(TutorialData.Step step, bool clicksThrough)
    {
        TutorialTarget target = TutorialTarget.Find(step.targetId);

        if (target == null && !string.IsNullOrEmpty(step.targetId) && warnedTarget != step.targetId)
        {
            warnedTarget = step.targetId;
            Debug.LogWarning("TutorialGuide: no active target with the id " + step.targetId + ".");
        }

        // A step that waits for the player can't dim the screen if there is nothing to click.
        if (clicksThrough && target == null)
        {
            spotlight.Hide();
            spotlightOn = false;
            return;
        }

        spotlight.Show(target != null ? target.Rect : null, clicksThrough);
        spotlightOn = true;
    }

    private void HideUi()
    {
        panel.SetActive(false);
        spotlight.Hide();
        spotlightOn = false;
    }

    // While the character talks, the game's own buttons, keys and cursor are off.
    private void Hold(TutorialData.Place place)
    {
        switch (place)
        {
            case TutorialData.Place.Menu:
                menu.LeaveMenu(MenuController.State.Tutorial);
                break;
            case TutorialData.Place.Selector:
                menu.SetState(MenuController.State.Tutorial);
                break;
            case TutorialData.Place.Machine:
                machineScene.LeaveShop(MachineSceneController.State.Tutorial);
                break;
        }

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Release(TutorialData.Place place)
    {
        switch (place)
        {
            case TutorialData.Place.Menu:
                menu.ReturnToMenu();
                break;
            case TutorialData.Place.Selector:
                menu.SetState(MenuController.State.Selecting);
                if (selector != null) selector.RestoreSelection();
                break;
            case TutorialData.Place.Machine:
                machineScene.ReturnToShop();
                break;
        }
    }

    // Enter or Space can reach a button twice in the same frame (this script and the EventSystem Submit).
    // Only the first action of a frame counts, and none in the frame a step opened.
    private bool CanAct()
    {
        if (Time.frameCount == lastActionFrame || Time.frameCount == openedFrame) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void ReadContinueKey()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
        {
            OnContinueClicked();
        }
    }

    private void OnContinueClicked()
    {
        if (phase != Phase.Talking || !CanAct()) return;

        Advance();
    }

    // Skipping ends the tutorial for good on this browser and gives the game back.
    private void OnSkipClicked()
    {
        if (phase == Phase.Off || !CanAct()) return;

        if (phase == Phase.Talking) Release(data.Get(index).place);
        phase = Phase.Off;
        Finish();
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }

#if UNITY_EDITOR
    [ContextMenu("Reset Tutorial")]
    private void ResetTutorial()
    {
        TutorialSave.Reset();
    }
#endif
}