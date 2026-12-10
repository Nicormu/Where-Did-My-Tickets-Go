using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MachineSelector : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MenuController controller;
    [SerializeField] private PlayTransition playTransition;
    [SerializeField] private GameObject selectionPanel;
    [SerializeField] private CanvasGroup selectionGroup;
    [SerializeField] private GameObject menuMachine;
    [SerializeField] private GameObject mainMenuPanelToHide;
    [SerializeField] private MachineTransition machineTransition;

    [Header("Machines")]
    [SerializeField] private MachineData[] machines;

    [Header("Table")]
    [SerializeField] private RectTransform table;
    [SerializeField] private MachineSlot slotPrefab;
    [SerializeField] private Vector2 radius = new Vector2(450f, 120f);
    [SerializeField, Range(0.1f, 1f)] private float backScale = 0.6f;
    [SerializeField] private Color backTint = new Color(0.5f, 0.5f, 0.5f, 1f);
    [SerializeField] private Color lockedTint = new Color(0.3f, 0.3f, 0.3f, 1f);

    [Header("Buttons")]
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button selectButton;
    [SerializeField] private Button returnButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text ticketsText;
    [SerializeField] private TMP_Text selectLabel1;
    [SerializeField] private TMP_Text selectLabel2;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private string selectKey = "selector.select";
    [SerializeField] private string buyKey = "selector.buy";

    [Header("Timing (seconds)")]
    [SerializeField] private float turnTime = 0.5f;
    [SerializeField] private float fadeTime = 0.3f;

    [Header("Transition UI")]
    [SerializeField] private CanvasGroup inputBlockerCanvasGroup;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip turnClip;
    [SerializeField] private AudioClip confirmClip;
    [SerializeField] private AudioClip buyClip;
    [SerializeField] private AudioClip deniedClip;

    [Header("Feedback (optional)")]
    [SerializeField] private NoFundsPulse fundsPulse;

    private MachineSlot[] slots;
    private float[] depths;
    private int currentIndex;
    private float tableAngle;
    private float turnStartAngle;
    private float turnTargetAngle;
    private float turnProgress;
    private bool turning;
    private float fade;
    private float fadeTarget;
    private int lastActionFrame = -1;

    private float SeatStep => 360f / Mathf.Max(1, machines.Length);

    private float SeatAngle(int index)
    {
        return index * SeatStep;
    }

    private void OnValidate()
    {
        turnTime = Mathf.Max(0.05f, turnTime);
        fadeTime = Mathf.Max(0.01f, fadeTime);
        radius.x = Mathf.Max(0f, radius.x);
        radius.y = Mathf.Max(0f, radius.y);
        if (controller == null) controller = GetComponent<MenuController>();
        if (playTransition == null) playTransition = GetComponent<PlayTransition>();
        if (machineTransition == null) machineTransition = GetComponent<MachineTransition>();
    }

    private void Start()
    {
        BuildSlots();

        leftButton.onClick.AddListener(OnLeftClicked);
        rightButton.onClick.AddListener(OnRightClicked);
        selectButton.onClick.AddListener(OnSelectClicked);
        returnButton.onClick.AddListener(OnReturnClicked);

        if (MachineTransition.ShouldZoomOut)
        {
            MachineTransition.ShouldZoomOut = false;
            StartCoroutine(ReturnFromMachineRoutine());
        }
        else
        {
            selectionPanel.SetActive(false);
        }
    }

    private IEnumerator ReturnFromMachineRoutine()
    {
        if (!string.IsNullOrEmpty(MachineTransition.LastMachineId))
        {
            SelectMachine(MachineTransition.LastMachineId);
        }

        if (inputBlockerCanvasGroup != null)
        {
            inputBlockerCanvasGroup.interactable = true;
            inputBlockerCanvasGroup.blocksRaycasts = true;
        }

        yield return null;

        if (mainMenuPanelToHide != null)
        {
            mainMenuPanelToHide.SetActive(false);
        }

        menuMachine.SetActive(false);
        selectionPanel.SetActive(true);
        selectionGroup.alpha = 1f;
        fade = 1f;
        fadeTarget = 1f;
        turning = false;
        tableAngle = SeatAngle(currentIndex);
        controller.SetState(MenuController.State.Selecting);

        ApplyLayout();
        RefreshUI();

        if (machineTransition != null)
        {
            machineTransition.PlayZoomOut(slots[currentIndex].Rect, () =>
            {
                if (inputBlockerCanvasGroup != null)
                {
                    inputBlockerCanvasGroup.interactable = false;
                    inputBlockerCanvasGroup.blocksRaycasts = false;
                }
                slots[currentIndex].StartSpin();
                RestoreSelection();
            });
        }
        else
        {
            if (inputBlockerCanvasGroup != null)
            {
                inputBlockerCanvasGroup.interactable = false;
                inputBlockerCanvasGroup.blocksRaycasts = false;
            }
            slots[currentIndex].StartSpin();
            RestoreSelection();
        }
    }

    private void OnDestroy()
    {
        leftButton.onClick.RemoveListener(OnLeftClicked);
        rightButton.onClick.RemoveListener(OnRightClicked);
        selectButton.onClick.RemoveListener(OnSelectClicked);
        returnButton.onClick.RemoveListener(OnReturnClicked);
    }

    private void Update()
    {
        UpdateFade();
        UpdateTurn();
        ReadKeyboard();
        ReadMouseScroll();
    }

    public void SelectMachine(string id)
    {
        for (int i = 0; i < machines.Length; i++)
        {
            if (machines[i].Id == id)
            {
                currentIndex = i;
                return;
            }
        }
    }

    public bool Open()
    {
        if (machines == null || machines.Length == 0)
        {
            Debug.LogWarning("MachineSelector: no machines assigned, going back to the menu.");
            return false;
        }

        selectionPanel.SetActive(true);
        selectionGroup.alpha = 0f;
        fade = 0f;
        fadeTarget = 1f;

        turning = false;
        tableAngle = SeatAngle(currentIndex);
        ApplyLayout();
        RefreshUI();
        slots[currentIndex].StartSpin();
        RestoreSelection();
        return true;
    }

    public void RestoreSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(selectButton.gameObject);
        }
    }

    private bool ReturnIsLeft => returnButton.transform.position.x < selectButton.transform.position.x;

    private void Focus(Button button)
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }

    private void ConfirmFocused()
    {
        bool onReturn = EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject == returnButton.gameObject;

        if (onReturn) OnReturnClicked();
        else OnSelectClicked();
    }

    private void BuildSlots()
    {
        if (machines == null) machines = new MachineData[0];

        List<MachineData> valid = new List<MachineData>();
        foreach (MachineData machine in machines)
        {
            if (machine != null) valid.Add(machine);
        }

        if (valid.Count != machines.Length)
        {
            Debug.LogWarning("MachineSelector: some Machines entries are empty, skipping them.");
        }

        machines = valid.ToArray();
        slots = new MachineSlot[machines.Length];
        depths = new float[machines.Length];

        for (int i = 0; i < machines.Length; i++)
        {
            slots[i] = Instantiate(slotPrefab, table);
            slots[i].name = "Slot " + machines[i].DisplayName;
            slots[i].Setup(machines[i]);
        }
    }

    private void UpdateFade()
    {
        if (Mathf.Approximately(fade, fadeTarget)) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        fade = Mathf.MoveTowards(fade, fadeTarget, dt / fadeTime);
        selectionGroup.alpha = fade;

        if (!Mathf.Approximately(fade, fadeTarget)) return;

        if (fadeTarget > 0f) menuMachine.SetActive(false);
        else selectionPanel.SetActive(false);
    }

    private void UpdateTurn()
    {
        if (!turning) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        turnProgress = Mathf.MoveTowards(turnProgress, 1f, dt / turnTime);

        float eased = turnProgress * turnProgress * (3f - 2f * turnProgress);
        tableAngle = Mathf.Lerp(turnStartAngle, turnTargetAngle, eased);
        ApplyLayout();

        if (turnProgress < 1f) return;

        turning = false;
        tableAngle = SeatAngle(currentIndex);
        ApplyLayout();
        slots[currentIndex].StartSpin();
    }

    private void ReadKeyboard()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || controller.CurrentState != MenuController.State.Selecting) return;

        if (kb.eKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) Turn(1);
        else if (kb.qKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) Turn(-1);

        if (kb.aKey.wasPressedThisFrame) Focus(ReturnIsLeft ? returnButton : selectButton);
        else if (kb.dKey.wasPressedThisFrame) Focus(ReturnIsLeft ? selectButton : returnButton);

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) ConfirmFocused();
        if (kb.escapeKey.wasPressedThisFrame) OnReturnClicked();
    }

    private void ReadMouseScroll()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || controller.CurrentState != MenuController.State.Selecting) return;

        float scrollY = mouse.scroll.y.ReadValue();

        if (scrollY > 0f)
        {
            Turn(-1);
            RestoreSelection();
        }
        else if (scrollY < 0f)
        {
            Turn(1);
            RestoreSelection();
        }
    }

    private bool CanAct()
    {
        if (turning || !controller.CanClick(MenuController.State.Selecting)) return false;
        if (Time.frameCount == lastActionFrame) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void Turn(int direction)
    {
        int count = machines.Length;
        if (count < 2 || !CanAct()) return;

        int next = ((currentIndex + direction) % count + count) % count;

        float target = direction > 0
            ? tableAngle + Mathf.Repeat(SeatAngle(next) - tableAngle, 360f)
            : tableAngle - Mathf.Repeat(tableAngle - SeatAngle(next), 360f);

        slots[currentIndex].SettleToFront();

        currentIndex = next;
        turnStartAngle = tableAngle;
        turnTargetAngle = target;
        turnProgress = 0f;
        turning = true;

        RefreshUI();
        SfxPlayer.Play(turnClip);
    }

    private void ApplyLayout()
    {
        int count = slots.Length;

        for (int i = 0; i < count; i++)
        {
            float angle = (SeatAngle(i) - tableAngle) * Mathf.Deg2Rad;
            float depth = Mathf.Cos(angle);
            float near = (depth + 1f) * 0.5f;
            depths[i] = depth;

            MachineSlot slot = slots[i];
            slot.Rect.anchoredPosition = new Vector2(Mathf.Sin(angle) * radius.x, (1f - depth) * 0.5f * radius.y);
            slot.Rect.localScale = Vector3.one * Mathf.Lerp(backScale, 1f, near);

            Color tint = Color.Lerp(backTint, Color.white, near);
            if (!SaveData.IsUnlocked(machines[i])) tint *= lockedTint;
            slot.Image.color = tint;
        }

        for (int i = 0; i < count; i++)
        {
            int rank = 0;
            for (int j = 0; j < count; j++)
            {
                if (depths[j] < depths[i] || (Mathf.Approximately(depths[j], depths[i]) && j < i)) rank++;
            }

            slots[i].transform.SetSiblingIndex(rank);
        }
    }

    private void RefreshUI()
    {
        MachineData machine = machines[currentIndex];
        bool unlocked = SaveData.IsUnlocked(machine);
        int tickets = SaveData.Tickets;

        string actionWord = Localization.Get(unlocked ? selectKey : buyKey);

        nameText.text = machine.DisplayName;
        ticketsText.text = tickets.ToString();
        selectLabel1.text = actionWord;
        selectLabel2.text = actionWord;

        priceText.gameObject.SetActive(!unlocked);
        if (!unlocked) priceText.text = machine.Price.ToString();

        bool canTurn = machines.Length > 1;
        leftButton.interactable = canTurn;
        rightButton.interactable = canTurn;
    }

    private void OnLeftClicked()
    {
        Turn(-1);
        RestoreSelection();
    }

    private void OnRightClicked()
    {
        Turn(1);
        RestoreSelection();
    }

    private void OnSelectClicked()
    {
        if (!CanAct()) return;

        MachineData machine = machines[currentIndex];

        if (!SaveData.IsUnlocked(machine))
        {
            if (!SaveData.TryBuy(machine))
            {
                ShowDenied();
                return;
            }

            SfxPlayer.Play(buyClip);
            ApplyLayout();
            RefreshUI();
            return;
        }

        if (string.IsNullOrEmpty(machine.SceneName))
        {
            Debug.LogWarning("MachineSelector: " + machine.DisplayName + " has no scene name.");
            return;
        }

        controller.SetState(MenuController.State.Loading);
        SfxPlayer.Play(confirmClip);

        if (inputBlockerCanvasGroup != null)
        {
            inputBlockerCanvasGroup.interactable = true;
            inputBlockerCanvasGroup.blocksRaycasts = true;
        }

        slots[currentIndex].SettleToFront(() =>
        {
            if (machineTransition != null)
            {
                machineTransition.PlayZoomIn(slots[currentIndex].Rect, machine.Id, machine.SceneName);
            }
            else
            {
                SceneManager.LoadScene(machine.SceneName);
            }
        });
    }

    private void ShowDenied()
    {
        SfxPlayer.Play(deniedClip);
        if (fundsPulse != null) fundsPulse.Play();
        UIShake.PlayOn(selectButton);
    }

    private void OnReturnClicked()
    {
        if (!CanAct()) return;

        if (mainMenuPanelToHide != null)
        {
            mainMenuPanelToHide.SetActive(true);
        }

        fadeTarget = 0f;
        menuMachine.SetActive(true);
        playTransition.Back();
    }

#if UNITY_EDITOR
    [ContextMenu("Add 100 Tickets")]
    private void AddTestTickets()
    {
        SaveData.AddTickets(100);
        RefreshIfOpen();
    }

    [ContextMenu("Clear Save Data")]
    private void ClearTestSave()
    {
        SaveData.ClearAll();
        RefreshIfOpen();
    }

    private void RefreshIfOpen()
    {
        if (!Application.isPlaying || slots == null || !selectionPanel.activeSelf) return;

        ApplyLayout();
        RefreshUI();
    }
#endif
}