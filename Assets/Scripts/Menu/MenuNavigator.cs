using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MenuNavigator : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Button[] buttons;
    [SerializeField] private RectTransform cursor;

    [Header("Navigation")]
    [SerializeField] private bool wrapAround = true;
    [SerializeField] private bool horizontal = false;
    [SerializeField] private float repeatDelay = 0.25f;

    [Header("Cursor offset")]
    [SerializeField] private Vector2 cursorOffset = new Vector2(-40f, 0f);

    [Header("Audio")]
    [SerializeField] private AudioSource moveSource;
    [SerializeField] private AudioSource selectSource;

    private int currentIndex;
    private float holdTimer;
    private int lastDirection;
    private bool active = true;

    public int CurrentIndex => currentIndex;

    public void SetActive(bool isActive)
    {
        active = isActive;
        if (cursor != null) cursor.gameObject.SetActive(isActive);
        if (isActive) SelectIndex(currentIndex, false);
    }

    private void OnEnable()
    {
        if (buttons != null && buttons.Length > 0)
        {
            SelectIndex(0, false);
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

    private void Step(int delta)
    {
        int count = buttons.Length;
        int next = currentIndex + delta;

        if (wrapAround)
        {
            next = (next % count + count) % count;
        }
        else
        {
            next = Mathf.Clamp(next, 0, count - 1);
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

            if (cursor != null)
            {
                cursor.position = target.transform.position;
                cursor.anchoredPosition += cursorOffset;
            }
        }

        if (playSound && moveSource != null && moveSource.clip != null)
        {
            moveSource.Play();
        }
    }

    public void Confirm()
    {
        if (buttons == null || buttons.Length == 0) return;

        Button target = buttons[currentIndex];
        if (target != null && target.interactable)
        {
            if (selectSource != null && selectSource.clip != null)
            {
                selectSource.Play();
            }
            target.onClick.Invoke();
        }
    }
}