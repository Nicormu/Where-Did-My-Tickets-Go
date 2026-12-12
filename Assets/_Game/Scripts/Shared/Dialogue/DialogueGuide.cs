using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DialogueGuide : MonoBehaviour
{
    private enum Phase { Off, Talking, Acting, Timed }
    private enum TimedStage { Typing, Holding, Fading }

    [Header("Pieces")]
    [SerializeField] private DialogueData data;
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private DialogueSpotlight spotlight;
    [SerializeField] private PanelFade fadePanel;
    [SerializeField] private DialogueBox box;

    [Header("Menu scene")]
    [SerializeField] private MenuController menu;
    [SerializeField] private MachineSelector selector;

    [Header("Machine scene")]
    [SerializeField] private MachineSceneController machineScene;

    [Header("Machine to buy")]
    [SerializeField] private MachineData machine;

    [Header("Buttons (optional)")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button skipButton;

    private DialogueData current;
    private System.Action onFinished;
    private Phase phase = Phase.Off;
    private TimedStage timedStage = TimedStage.Typing;
    private float timer;
    private int index;
    private bool spotlightOn;
    private string warnedTarget = "";
    private int lastActionFrame = -1;
    private int openedFrame = -1;

    private readonly Vector3[] worldCorners = new Vector3[4];

    private Canvas overriddenTargetCanvas;
    private bool addedTargetCanvas;
    private int originalTargetSortingOrder;
    private bool originalTargetOverrideSorting;
    private GraphicRaycaster addedTargetRaycaster;

    private Canvas overriddenPanelCanvas;
    private bool addedPanelCanvas;
    private int originalPanelSortingOrder;
    private bool originalPanelOverrideSorting;
    private GraphicRaycaster addedPanelRaycaster;

    public bool IsPlaying => current != null;

    private void OnValidate()
    {
        if (spotlight == null) spotlight = GetComponentInChildren<DialogueSpotlight>(true);
        if (box == null) box = GetComponent<DialogueBox>();
    }

    private void Start()
    {
        HideUi();

        if (box == null)
        {
            Debug.LogWarning("DialogueGuide: assign the Dialogue Box.");
            enabled = false;
            return;
        }

        if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
        if (skipButton != null) skipButton.onClick.AddListener(OnSkipClicked);

        if (playOnStart && data != null) Play(data);
    }

    private void OnDestroy()
    {
        ClearTargetHighlight();
        ClearPanelSorting();
        SetFadePanelRaycasts(false);
        if (continueButton != null) continueButton.onClick.RemoveListener(OnContinueClicked);
        if (skipButton != null) skipButton.onClick.RemoveListener(OnSkipClicked);
    }

    private void Update()
    {
        if (current == null) return;

        if (phase == Phase.Talking)
        {
            ReadContinueKey();
            return;
        }

        if (phase == Phase.Timed)
        {
            UpdateTimed(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            return;
        }

        DialogueData.Step step = current.Get(index);

        if (phase == Phase.Acting)
        {
            if (IsDone(step.finish))
            {
                Advance();
                return;
            }

            DialogueData.Place? now = CurrentPlace();
            if (step.place != DialogueData.Place.Any && now.HasValue && now.Value != step.place)
            {
                phase = Phase.Off;
                HideUi();
            }

            return;
        }

        if (PlaceMatches(step.place)) Open();
    }

    private void LateUpdate()
    {
        if (current == null || phase == Phase.Off) return;

        DialogueData.Step step = current.Get(index);
        bool clicksThrough = phase != Phase.Talking;

        if (!spotlightOn || (overriddenTargetCanvas == null && !string.IsNullOrEmpty(step.targetId)))
        {
            ShowSpotlight(step, clicksThrough);
        }

        box.SetAtTop(TargetIsLow(step.targetId));

        if (phase != Phase.Acting) return;

        DialogueTarget target = DialogueTarget.Find(step.targetId);
        if (target == null) return;

        if (target.Navigator != null)
        {
            if (target.Navigator.CurrentIndex != target.MenuIndex) target.Navigator.SelectIndex(target.MenuIndex, false);
            return;
        }
    }

    // Starts a dialogue. If it saves progress and was already finished, it only calls finished.
    public void Play(DialogueData dialogue, System.Action finished = null)
    {
        if (box == null)
        {
            Debug.LogWarning("DialogueGuide: assign the Dialogue Box.");
            return;
        }

        if (dialogue == null || dialogue.Count == 0 || (dialogue.SaveProgress && DialogueSave.IsDone(dialogue.Id)))
        {
            if (finished != null) finished();
            return;
        }

        Stop();

        current = dialogue;
        onFinished = finished;
        index = dialogue.SaveProgress ? DialogueSave.GetStep(dialogue.Id) : 0;
        phase = Phase.Off;

        if (index >= dialogue.Count) Finish();
    }

    // Closes the dialogue without finishing it: nothing is saved and the callback is dropped.
    public void Stop()
    {
        if (current == null) return;

        if (phase == Phase.Talking) Release(current.Get(index).place);

        phase = Phase.Off;
        current = null;
        onFinished = null;
        HideUi();
    }

    // The dialogue goes to the top when the target is in the lower half, so it never covers it.
    private bool TargetIsLow(string targetId)
    {
        DialogueTarget target = DialogueTarget.Find(targetId);
        RectTransform parent = box.PanelParent;
        if (target == null || target.Rect == null || parent == null) return false;

        Rect area = parent.rect;
        if (area.height <= 0.001f) return false;

        target.Rect.GetWorldCorners(worldCorners);
        Vector3 worldCenter = (worldCorners[0] + worldCorners[2]) * 0.5f;
        Vector2 local = parent.InverseTransformPoint(worldCenter);

        return (local.y - area.yMin) / area.height < 0.5f;
    }

    private DialogueData.Place? CurrentPlace()
    {
        if (menu != null)
        {
            switch (menu.CurrentState)
            {
                case MenuController.State.Menu: return DialogueData.Place.Menu;
                case MenuController.State.Selecting: return DialogueData.Place.Selector;
                case MenuController.State.Tutorial:
                    return index < current.Count ? current.Get(index).place : (DialogueData.Place?)null;
                default: return null;
            }
        }

        if (machineScene != null)
        {
            if (machineScene.CurrentState == MachineSceneController.State.Shop
                || machineScene.CurrentState == MachineSceneController.State.Tutorial)
            {
                return DialogueData.Place.Machine;
            }
        }

        return null;
    }

    private bool PlaceMatches(DialogueData.Place place)
    {
        if (place == DialogueData.Place.Any) return true;

        return CurrentPlace() == place;
    }

    private bool IsDone(DialogueData.Finish finish)
    {
        switch (finish)
        {
            case DialogueData.Finish.PlayPressed:
                return menu != null && (menu.CurrentState == MenuController.State.Sliding || menu.CurrentState == MenuController.State.Selecting);
            case DialogueData.Finish.MachineBought:
                return machine != null && SaveData.IsUnlocked(machine);
            case DialogueData.Finish.MachineChosen:
                return menu != null && menu.CurrentState == MenuController.State.Loading;
            case DialogueData.Finish.RunStarted:
                return machineScene != null && machineScene.CurrentState == MachineSceneController.State.Playing;
            default:
                return false;
        }
    }

    private void Open()
    {
        DialogueData.Step step = current.Get(index);

        if (step.finish != DialogueData.Finish.Click && IsDone(step.finish))
        {
            Advance();
            return;
        }

        bool talking = step.finish == DialogueData.Finish.Click;
        openedFrame = Time.frameCount;

        SetContinueVisible(talking);

        if (talking)
        {
            Hold(step.place);
            phase = Phase.Talking;
        }
        else if (step.finish == DialogueData.Finish.Timed)
        {
            phase = Phase.Timed;
            timedStage = TimedStage.Typing;
            timer = 0f;
        }
        else
        {
            phase = Phase.Acting;
        }

        box.SetAtTop(TargetIsLow(step.targetId));
        box.Show(step.portrait, step.nameKey, step.textKey, step.iconOnRight, step.flipIcon);
        ShowSpotlight(step, !talking);
    }

    // Timed steps: type, hold, fade out. The last one holds and then closes the dialogue.
    private void UpdateTimed(float dt)
    {
        if (timedStage == TimedStage.Typing)
        {
            if (box.IsTyping) return;

            timedStage = TimedStage.Holding;
            timer = 0f;
            return;
        }

        if (timedStage == TimedStage.Holding)
        {
            timer += dt;
            if (timer < current.HoldTime) return;

            if (index >= current.Count - 1)
            {
                Finish();
                return;
            }

            timedStage = TimedStage.Fading;
            timer = 0f;
            return;
        }

        timer += dt;
        float t = current.FadeOutTime > 0f ? Mathf.Clamp01(timer / current.FadeOutTime) : 1f;
        box.SetAlpha(1f - t);

        if (t >= 1f) Advance();
    }

    private void Advance()
    {
        ClearTargetHighlight();

        DialogueData.Step done = current.Get(index);
        if (phase == Phase.Talking) Release(done.place);
        phase = Phase.Off;

        index++;
        if (index >= current.Count)
        {
            Finish();
            return;
        }

        if (current.SaveProgress) DialogueSave.SetStep(current.Id, index);

        if (PlaceMatches(current.Get(index).place)) Open();
        else HideUi();
    }

    private void Finish()
    {
        if (current == null) return;

        if (current.SaveProgress) DialogueSave.Finish(current.Id);

        System.Action callback = onFinished;
        current = null;
        onFinished = null;
        phase = Phase.Off;

        ClearTargetHighlight();
        ClearPanelSorting();
        HideUi();

        if (callback != null) callback();
    }

    private void ShowSpotlight(DialogueData.Step step, bool clicksThrough)
    {
        ClearTargetHighlight();

        bool hasTargetId = !string.IsNullOrEmpty(step.targetId);
        DialogueTarget target = hasTargetId ? DialogueTarget.Find(step.targetId) : null;

        if (target == null && hasTargetId && warnedTarget != step.targetId)
        {
            warnedTarget = step.targetId;
            Debug.LogWarning("DialogueGuide: no active target with the id " + step.targetId + ".");
        }

        if (target == null)
        {
            HideFadePanel();
            if (spotlight != null) spotlight.Hide();
            EnsurePanelAboveFadePanel();
            spotlightOn = false;
            return;
        }

        if (fadePanel != null)
        {
            if (!fadePanel.gameObject.activeSelf || fadePanel.IsClosing)
            {
                fadePanel.gameObject.SetActive(false);
                fadePanel.gameObject.SetActive(true);
            }
            // While acting, the fade panel can't block the clicks meant for the highlighted button.
            SetFadePanelRaycasts(!clicksThrough);
        }

        if (spotlight != null)
        {
            spotlight.Show(target.Rect, clicksThrough);
        }

        spotlightOn = true;

        EnsurePanelAboveFadePanel();
        HighlightTargetOverFadePanel(target.gameObject);
    }

    private void HideFadePanel()
    {
        if (fadePanel == null) return;

        SetFadePanelRaycasts(false);
        if (fadePanel.gameObject.activeInHierarchy)
        {
            fadePanel.FadeOut();
        }
    }

    private void SetFadePanelRaycasts(bool blockRaycasts)
    {
        if (fadePanel == null) return;

        CanvasGroup cg = fadePanel.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.blocksRaycasts = blockRaycasts;
        }

        Graphic[] graphics = fadePanel.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            graphics[i].raycastTarget = blockRaycasts;
        }
    }

    private int GetFadeBaseSortingOrder()
    {
        Canvas fadeCanvas = fadePanel != null ? fadePanel.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
        return fadeCanvas != null ? fadeCanvas.sortingOrder : 0;
    }

    private void EnsurePanelAboveFadePanel()
    {
        GameObject panel = box.Panel;
        if (panel == null) return;

        int baseOrder = GetFadeBaseSortingOrder();

        if (overriddenPanelCanvas == null)
        {
            overriddenPanelCanvas = panel.GetComponent<Canvas>();
            if (overriddenPanelCanvas == null)
            {
                overriddenPanelCanvas = panel.AddComponent<Canvas>();
                addedPanelCanvas = true;
            }
            else
            {
                originalPanelOverrideSorting = overriddenPanelCanvas.overrideSorting;
                originalPanelSortingOrder = overriddenPanelCanvas.sortingOrder;
                addedPanelCanvas = false;
            }
        }

        overriddenPanelCanvas.overrideSorting = true;
        overriddenPanelCanvas.sortingOrder = baseOrder + 20;

        if (addedPanelRaycaster == null)
        {
            addedPanelRaycaster = panel.GetComponent<GraphicRaycaster>();
            if (addedPanelRaycaster == null)
            {
                addedPanelRaycaster = panel.AddComponent<GraphicRaycaster>();
            }
        }
        addedPanelRaycaster.enabled = true;
    }

    private void ClearPanelSorting()
    {
        // While the Canvas stays on the object, its GraphicRaycaster has to stay on for the mouse to work.
        if (overriddenPanelCanvas != null)
        {
            if (addedPanelCanvas)
            {
                overriddenPanelCanvas.overrideSorting = false;
            }
            else
            {
                overriddenPanelCanvas.overrideSorting = originalPanelOverrideSorting;
                overriddenPanelCanvas.sortingOrder = originalPanelSortingOrder;
            }
        }
    }

    private void HighlightTargetOverFadePanel(GameObject targetObj)
    {
        int baseOrder = GetFadeBaseSortingOrder();

        overriddenTargetCanvas = targetObj.GetComponent<Canvas>();
        if (overriddenTargetCanvas == null)
        {
            overriddenTargetCanvas = targetObj.AddComponent<Canvas>();
            addedTargetCanvas = true;
        }
        else
        {
            originalTargetOverrideSorting = overriddenTargetCanvas.overrideSorting;
            originalTargetSortingOrder = overriddenTargetCanvas.sortingOrder;
            addedTargetCanvas = false;
        }

        overriddenTargetCanvas.overrideSorting = true;
        overriddenTargetCanvas.sortingOrder = baseOrder + 10;

        // A sub-Canvas always needs an active GraphicRaycaster to get mouse clicks.
        addedTargetRaycaster = targetObj.GetComponent<GraphicRaycaster>();
        if (addedTargetRaycaster == null)
        {
            addedTargetRaycaster = targetObj.AddComponent<GraphicRaycaster>();
        }
        addedTargetRaycaster.enabled = true;
    }

    private void ClearTargetHighlight()
    {
        // The GraphicRaycaster stays on: with its Canvas still on the object, turning it off
        // would stop the mouse from detecting the target.
        if (overriddenTargetCanvas != null)
        {
            if (addedTargetCanvas)
            {
                overriddenTargetCanvas.overrideSorting = false;
            }
            else
            {
                overriddenTargetCanvas.overrideSorting = originalTargetOverrideSorting;
                overriddenTargetCanvas.sortingOrder = originalTargetSortingOrder;
            }
            overriddenTargetCanvas = null;
            addedTargetCanvas = false;
        }
        addedTargetRaycaster = null;
    }

    private void HideUi()
    {
        ClearTargetHighlight();
        ClearPanelSorting();
        if (box != null) box.Hide();
        HideFadePanel();
        if (spotlight != null) spotlight.Hide();
        spotlightOn = false;
    }

    private void Hold(DialogueData.Place place)
    {
        switch (place)
        {
            case DialogueData.Place.Menu:
                menu.LeaveMenu(MenuController.State.Tutorial);
                break;
            case DialogueData.Place.Selector:
                menu.SetState(MenuController.State.Tutorial);
                break;
            case DialogueData.Place.Machine:
                machineScene.LeaveShop(MachineSceneController.State.Tutorial);
                break;
        }

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Release(DialogueData.Place place)
    {
        switch (place)
        {
            case DialogueData.Place.Menu:
                menu.ReturnToMenu();
                break;
            case DialogueData.Place.Selector:
                menu.SetState(MenuController.State.Selecting);
                if (selector != null) selector.RestoreSelection();
                break;
            case DialogueData.Place.Machine:
                machineScene.ReturnToShop();
                break;
        }
    }

    private void SetContinueVisible(bool visible)
    {
        if (continueButton != null) continueButton.gameObject.SetActive(visible);
    }

    private bool CanAct()
    {
        if (Time.frameCount == lastActionFrame || Time.frameCount == openedFrame) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void ReadContinueKey()
    {
        if (DialogueBox.ContinuePressed()) OnContinueClicked();
    }

    private void OnContinueClicked()
    {
        if (current == null || phase != Phase.Talking || !CanAct()) return;

        if (box.IsTyping)
        {
            box.CompleteTyping();
            return;
        }

        Advance();
    }

    private void OnSkipClicked()
    {
        if (current == null || phase == Phase.Off || !CanAct()) return;

        if (phase == Phase.Talking) Release(current.Get(index).place);
        phase = Phase.Off;
        Finish();
    }

#if UNITY_EDITOR
    [ContextMenu("Reset Dialogue")]
    private void ResetDialogue()
    {
        if (data != null) DialogueSave.Reset(data.Id);
    }
#endif
}