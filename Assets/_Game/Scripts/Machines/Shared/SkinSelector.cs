using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class SkinSelector : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private MachineSceneController controller;
    [SerializeField] private MenuNavigator shopNavigator;

    [Header("Skins")]
    [SerializeField] private SkinData[] skins;

    [Header("Table")]
    [SerializeField] private RectTransform table;
    [SerializeField] private SkinSlot slotPrefab;
    [SerializeField] private float spacing = 220f;
    [SerializeField, Range(0.1f, 1f)] private float sideScale = 0.7f;
    [SerializeField] private Color sideTint = new Color(0.55f, 0.55f, 0.55f, 1f);
    [SerializeField] private Color lockedTint = new Color(0.6f, 0.6f, 0.6f, 1f);

    [Header("Buttons")]
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button actionButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text nameText1;
    [SerializeField] private TMP_Text nameText2;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private TMP_Text actionLabel1;
    [SerializeField] private TMP_Text actionLabel2;
    [SerializeField] private string buyKey = "skins.buy";
    [SerializeField] private string equipKey = "skins.equip";
    [SerializeField] private string equippedKey = "skins.equipped";

    [Header("Input")]
    [SerializeField] private Key actionKey = Key.F;
    [SerializeField] private bool invertScrollWheel = false;

    [Header("Timing (seconds)")]
    [SerializeField] private float turnTime = 0.3f;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip turnClip;
    [SerializeField] private AudioClip confirmClip;
    [SerializeField] private AudioClip buyClip;
    [SerializeField] private AudioClip deniedClip;

    [Header("Feedback (optional)")]
    [SerializeField] private NoFundsPulse fundsPulse;

    private SkinSlot[] slots;
    private float[] depths;
    private int currentIndex;
    private float position;
    private float turnStart;
    private float turnTarget;
    private float turnProgress;
    private bool turning;
    private int lastActionFrame = -1;

    private void OnValidate()
    {
        spacing = Mathf.Max(0f, spacing);
        turnTime = Mathf.Max(0.05f, turnTime);
    }

    private void Awake()
    {
        if (skins != null && skins.Length > 0)
        {
            SkinSave.Register(skins);
        }
    }

    private void Start()
    {
        BuildSlots();

        leftButton.onClick.AddListener(OnLeftClicked);
        rightButton.onClick.AddListener(OnRightClicked);
        actionButton.onClick.AddListener(OnActionClicked);

        currentIndex = Mathf.Max(0, System.Array.IndexOf(skins, SkinSave.Equipped));
        position = currentIndex;

        ApplyLayout();
        RefreshUI();
    }

    private void OnDestroy()
    {
        leftButton.onClick.RemoveListener(OnLeftClicked);
        rightButton.onClick.RemoveListener(OnRightClicked);
        actionButton.onClick.RemoveListener(OnActionClicked);
    }

    private void OnEnable()
    {
        if (slots == null) return;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null) slots[i].ResetSpinMode();
        }
        ApplyLayout();
        RefreshUI();
    }

    private void OnDisable()
    {
        if (!turning) return;
        turning = false;
        position = currentIndex;
    }

    private void Update()
    {
        UpdateTurn();
        ReadInput();
    }

    private void BuildSlots()
    {
        if (skins == null || skins.Length == 0)
        {
            skins = SkinSave.All;
        }
        else
        {
            SkinSave.Register(skins);
            skins = SkinSave.All;
        }

        slots = new SkinSlot[skins.Length];
        depths = new float[skins.Length];

        if (skins.Length == 0)
        {
            Debug.LogWarning("SkinSelector: no skins assigned or found in Resources/Skins.");
            return;
        }

        for (int i = 0; i < skins.Length; i++)
        {
            slots[i] = Instantiate(slotPrefab, table);
            slots[i].name = "Slot " + skins[i].name;
            slots[i].Setup(skins[i]);
        }
    }

    private void UpdateTurn()
    {
        if (!turning) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        turnProgress = Mathf.MoveTowards(turnProgress, 1f, dt / turnTime);
        float eased = turnProgress * turnProgress * (3f - 2f * turnProgress);
        position = Mathf.Lerp(turnStart, turnTarget, eased);

        ApplyLayout();

        if (turnProgress < 1f) return;

        turning = false;
        position = currentIndex;
        ApplyLayout();
    }

    private void ReadInput()
    {
        if (controller.CurrentState != MachineSceneController.State.Shop) return;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.eKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) Turn(1);
            else if (kb.qKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) Turn(-1);

            if (actionKey != Key.None && kb[actionKey].wasPressedThisFrame) Act();
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                int dir = scrollY > 0f ? -1 : 1;
                if (invertScrollWheel) dir = -dir;
                Turn(dir);
            }
        }
    }

    private bool CanAct()
    {
        if (turning || skins == null || skins.Length == 0) return false;
        if (!controller.CanClick(MachineSceneController.State.Shop)) return false;
        if (Time.frameCount == lastActionFrame) return false;
        lastActionFrame = Time.frameCount;
        return true;
    }

    private void Turn(int direction)
    {
        int count = skins.Length;
        if (count < 2 || !CanAct()) return;

        // Reset the ball we are leaving back to its normal spin axis and speed.
        if (slots[currentIndex] != null) slots[currentIndex].ResetSpinMode();

        currentIndex = ((currentIndex + direction) % count + count) % count;

        if (slots[currentIndex] != null) slots[currentIndex].ResetSpinMode();

        turnStart = position;
        turnTarget = position + direction;
        turnProgress = 0f;
        turning = true;

        RefreshUI();
        SfxPlayer.Play(turnClip);
    }

    private void Act()
    {
        if (!CanAct()) return;

        SkinData skin = skins[currentIndex];
        if (!SkinSave.IsUnlocked(skin))
        {
            if (!SkinSave.TryBuy(skin))
            {
                ShowDenied();
                return;
            }

            SfxPlayer.Play(buyClip);
        }
        else if (!SkinSave.IsEquipped(skin))
        {
            SkinSave.Equip(skin);
            SfxPlayer.Play(confirmClip);
        }
        else
        {
            return;
        }

        ApplyLayout();
        RefreshUI();
    }

    private void ShowDenied()
    {
        SfxPlayer.Play(deniedClip);
        if (fundsPulse != null) fundsPulse.Play();
        UIShake.PlayOn(actionButton);
    }

    private void ApplyLayout()
    {
        int count = slots.Length;
        for (int i = 0; i < count; i++)
        {
            float offset = i - position;
            offset -= count * Mathf.Round(offset / count);

            float distance = Mathf.Abs(offset);
            float near = Mathf.Clamp01(1f - distance);
            depths[i] = -distance;

            SkinSlot slot = slots[i];
            slot.Rect.anchoredPosition = new Vector2(offset * spacing, 0f);
            slot.Rect.localScale = Vector3.one * Mathf.Lerp(sideScale, 1f, near);

            Color tint = Color.Lerp(sideTint, Color.white, near);
            if (!SkinSave.IsUnlocked(skins[i])) tint *= lockedTint;
            tint.a = Mathf.Clamp01(2f - distance);
            slot.Image.color = tint;

            // Only the active center ball can be dragged with the mouse.
            slot.Image.raycastTarget = !turning && i == currentIndex;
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
        if (skins == null || skins.Length == 0)
        {
            leftButton.interactable = false;
            rightButton.interactable = false;
            actionButton.interactable = false;
            return;
        }

        SkinData skin = skins[currentIndex];
        bool unlocked = SkinSave.IsUnlocked(skin);
        bool equipped = SkinSave.IsEquipped(skin);

        string title = Localization.Get(skin.NameKey);
        SetText(nameText1, title);
        SetText(nameText2, title);

        string actionWord = Localization.Get(!unlocked ? buyKey : (equipped ? equippedKey : equipKey));
        SetText(actionLabel1, actionWord);
        SetText(actionLabel2, actionWord);

        if (priceText != null)
        {
            priceText.gameObject.SetActive(!unlocked);
            if (!unlocked) priceText.text = skin.Price.ToString();
        }

        // A locked skin stays clickable without enough tickets, so it can answer that.
        actionButton.interactable = !unlocked || !equipped;

        bool canTurn = skins.Length > 1;
        leftButton.interactable = canTurn;
        rightButton.interactable = canTurn;
    }

    private void ReturnFocus()
    {
        if (shopNavigator != null) shopNavigator.SelectIndex(shopNavigator.CurrentIndex, false);
    }

    private void OnLeftClicked()
    {
        Turn(-1);
        ReturnFocus();
    }

    private void OnRightClicked()
    {
        Turn(1);
        ReturnFocus();
    }

    private void OnActionClicked()
    {
        Act();
        ReturnFocus();
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}