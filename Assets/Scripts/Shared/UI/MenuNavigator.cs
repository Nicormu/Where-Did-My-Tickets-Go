using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

public class MenuNavigator : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Button[] buttons;
    [SerializeField] private RectTransform cursor1;
    [SerializeField] private RectTransform cursor2;

    [Header("Navigation")]
    [SerializeField] private bool wrapAround = true;
    [SerializeField] private bool horizontal = false;
    [SerializeField] private float repeatDelay = 0.25f;

    [Header("Cursor offset")]
    [SerializeField] private Vector2 cursorOffset = new Vector2(0f, -8f);
    [SerializeField] private Vector2 frontCursorOffset = new Vector2(6f, -6f);
    [SerializeField] private float extraWidth = 10f;

    [Header("Audio")]
    [SerializeField] private AudioClip moveClip;
    [SerializeField] private AudioClip selectClip;

    private int currentIndex;
    private float holdTimer;
    private int lastDirection;
    private bool active = true;

    public int CurrentIndex => currentIndex;

    public void SetActive(bool isActive)
    {
        active = isActive;
        if (cursor1 != null && cursor2 != null)
        {
            cursor1.gameObject.SetActive(isActive);
            cursor2.gameObject.SetActive(isActive);
        }
        if (isActive) SelectIndex(ValidIndex(), false);
    }

    private void OnEnable()
    {
        if (buttons != null && buttons.Length > 0)
        {
            SelectIndex(FirstShown(), false);
        }
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (!active || kb == null || buttons == null || buttons.Length == 0) return;

        int direction = ReadDirection(kb);

        if (direction != 0)
        {
            if (direction != lastDirection)
            {
                Step(direction);
                holdTimer = repeatDelay;
            }
            else
            {
                holdTimer -= Time.unscaledDeltaTime;
                if (holdTimer <= 0f)
                {
                    Step(direction);
                    holdTimer = repeatDelay * 0.5f;
                }
            }
        }
        else
        {
            holdTimer = 0f;
        }

        lastDirection = direction;

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
        {
            Confirm();
        }
    }

    private int ReadDirection(Keyboard kb)
    {
        if (horizontal)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) return 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) return -1;
        }
        else
        {
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) return 1;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) return -1;
        }
        return 0;
    }

    private static bool IsShown(Button button)
    {
        return button != null && button.gameObject.activeInHierarchy;
    }

    private int FirstShown()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            if (IsShown(buttons[i])) return i;
        }
        return 0;
    }

    private int ValidIndex()
    {
        if (buttons == null || buttons.Length == 0) return currentIndex;

        int index = Mathf.Clamp(currentIndex, 0, buttons.Length - 1);
        return IsShown(buttons[index]) ? index : FirstShown();
    }

    private void Step(int delta)
    {
        int count = buttons.Length;
        int next = currentIndex;

        for (int i = 0; i < count; i++)
        {
            next += delta;

            if (wrapAround) next = (next % count + count) % count;
            else if (next < 0 || next >= count) return;

            if (IsShown(buttons[next])) break;
        }

        if (next != currentIndex)
        {
            SelectIndex(next, true);
        }
    }

    public void SelectIndex(int index, bool playSound = true)
    {
        if (buttons == null || buttons.Length == 0) return;

        currentIndex = Mathf.Clamp(index, 0, buttons.Length - 1);
        Button target = buttons[currentIndex];

        if (target != null)
        {
            target.Select();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target.gameObject);
            }

            if (cursor1 != null && cursor2 != null)
            {
                Canvas.ForceUpdateCanvases();

                TMP_Text tmpText = target.GetComponentInChildren<TMP_Text>();
                Text legacyText = target.GetComponentInChildren<Text>();

                float textWidth = 100f;

                if (tmpText != null)
                {
                    textWidth = tmpText.preferredWidth;
                }
                else if (legacyText != null)
                {
                    textWidth = legacyText.preferredWidth;
                }

                cursor1.position = target.transform.position;
                cursor1.anchoredPosition += cursorOffset;
                cursor1.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, textWidth + extraWidth);

                cursor2.position = target.transform.position;
                cursor2.anchoredPosition += cursorOffset + frontCursorOffset;
                cursor2.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, textWidth + extraWidth);
            }
        }

        if (playSound) SfxPlayer.Play(moveClip);
    }

    public void Confirm()
    {
        if (buttons == null || buttons.Length == 0) return;

        Button target = buttons[currentIndex];
        if (target != null && target.interactable)
        {
            SfxPlayer.Play(selectClip);
            target.onClick.Invoke();
        }
    }
}