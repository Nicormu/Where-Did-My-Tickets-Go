using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [Header("Pieces")]
    [SerializeField] private RectTransform targetTransform;
    [SerializeField] private Graphic targetGraphic;

    [Header("Scale")]
    [SerializeField] private float hoverScale = 1.08f;
    [SerializeField] private float transitionSpeed = 12f;

    [Header("Color")]
    [SerializeField] private bool tintOnHover = true;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = new Color(1f, 0.9f, 0.4f, 1f);

    [Header("Offset")]
    [SerializeField] private Vector2 hoverOffset = Vector2.zero;

    [Header("Audio (optional)")]
    [SerializeField] private AudioSource hoverSource;

    [Header("Menu cursor (optional)")]
    [SerializeField] private MenuNavigator navigator;
    [SerializeField] private int menuIndex;

    private Vector3 baseScale;
    private Vector2 basePosition;
    private bool isHovered;
    private bool isSelected;

    private bool IsActive => isHovered || isSelected;

    private void OnValidate()
    {
        transitionSpeed = Mathf.Max(0.1f, transitionSpeed);
        menuIndex = Mathf.Max(0, menuIndex);
        if (targetTransform == null) targetTransform = GetComponent<RectTransform>();
        if (targetGraphic == null) targetGraphic = GetComponent<Graphic>();
    }

    private void Awake()
    {
        if (targetTransform == null) targetTransform = GetComponent<RectTransform>();
        if (targetGraphic == null) targetGraphic = GetComponent<Graphic>();

        baseScale = targetTransform.localScale;
        basePosition = targetTransform.anchoredPosition;

        if (tintOnHover && targetGraphic != null)
        {
            targetGraphic.color = normalColor;
        }
    }

    private void OnDisable()
    {
        isHovered = false;
        isSelected = false;

        if (targetTransform != null)
        {
            targetTransform.localScale = baseScale;
            targetTransform.anchoredPosition = basePosition;
        }

        if (tintOnHover && targetGraphic != null)
        {
            targetGraphic.color = normalColor;
        }
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        float t = 1f - Mathf.Exp(-transitionSpeed * dt);

        if (targetTransform != null)
        {
            Vector3 desiredScale = IsActive ? baseScale * hoverScale : baseScale;
            Vector2 desiredPos = IsActive ? basePosition + hoverOffset : basePosition;

            targetTransform.localScale = Vector3.Lerp(targetTransform.localScale, desiredScale, t);
            targetTransform.anchoredPosition = Vector2.Lerp(targetTransform.anchoredPosition, desiredPos, t);
        }

        if (tintOnHover && targetGraphic != null)
        {
            Color desiredColor = IsActive ? hoverColor : normalColor;
            targetGraphic.color = Color.Lerp(targetGraphic.color, desiredColor, t);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!IsActive) PlayHoverSound();
        isHovered = true;

        // Moves the menu cursor to this button, so the mouse and the keyboard share one cursor.
        if (navigator != null && navigator.CurrentIndex != menuIndex)
        {
            navigator.SelectIndex(menuIndex);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!IsActive) PlayHoverSound();
        isSelected = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
    }

    private void PlayHoverSound()
    {
        if (hoverSource != null && hoverSource.clip != null)
        {
            hoverSource.Play();
        }
    }
}