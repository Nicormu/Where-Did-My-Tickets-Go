using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class DialogueBox : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private Image portraitImage;

    [Header("Texts")]
    [SerializeField] private TMP_Text nameText1;
    [SerializeField] private TMP_Text nameText2;
    [SerializeField] private TMP_Text bodyText1;
    [SerializeField] private TMP_Text bodyText2;

    [Header("Typewriter")]
    [SerializeField] private float charsPerSecond = 45f;

    [Header("Audio (optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip typeSound;
    [SerializeField] private int soundEveryNChars = 2;
    [SerializeField] private Vector2 pitchVariation = new Vector2(0.95f, 1.05f);

    [Header("Placement (needs Panel)")]
    [SerializeField] private bool placePanel = true;
    [SerializeField] private float panelBottomOffset = 180f;
    [SerializeField] private float panelTopOffset = 180f;
    [SerializeField] private float panelSmoothTime = 0.18f;

    [Header("Adaptive height (needs Panel)")]
    [SerializeField] private bool adaptHeight = true;
    [SerializeField] private float minPanelHeight = 160f;
    [SerializeField] private float maxPanelHeight = 280f;
    [SerializeField] private float heightPadding = 60f;

    [Header("Portrait side")]
    [SerializeField] private float sideSmoothTime = 0.25f;
    [SerializeField] private float swappedTextOffset = 0f;

    private bool typing;
    private float elapsed;
    private int visible;
    private int totalChars;
    private int lastSoundChar;

    private bool atTop;
    private bool placed;
    private bool alphaChanged;
    private float currentY;
    private float velocityY;
    private float targetHeight;
    private float heightVelocity;

    // The layout as it is in the scene: portrait on the left, text on the right.
    private bool layoutCached;
    private float iconBaseX;
    private float iconBaseScaleX = 1f;
    private float bodyBaseX;
    private RectTransform[] textRects;
    private float[] textBaseX;

    // 0 is the normal layout, 1 is the swapped one. The flip goes from 0 (normal) to 1 (mirrored).
    private float sideValue;
    private float sideTarget;
    private float sideVelocity;
    private float flipValue;
    private float flipTarget;
    private float flipVelocity;

    public GameObject Panel => panel;
    public RectTransform PanelParent => panelRect != null ? panelRect.parent as RectTransform : null;
    public bool IsTyping => typing;

    private TMP_Text Body => bodyText1 != null ? bodyText1 : bodyText2;

    private void OnValidate()
    {
        charsPerSecond = Mathf.Max(0f, charsPerSecond);
        soundEveryNChars = Mathf.Max(1, soundEveryNChars);
        panelSmoothTime = Mathf.Max(0.01f, panelSmoothTime);
        sideSmoothTime = Mathf.Max(0.01f, sideSmoothTime);
        minPanelHeight = Mathf.Max(50f, minPanelHeight);
        maxPanelHeight = Mathf.Max(minPanelHeight, maxPanelHeight);
        heightPadding = Mathf.Max(0f, heightPadding);
        if (panelRect == null && panel != null) panelRect = panel.GetComponent<RectTransform>();
    }

    private void Awake()
    {
        if (panelRect == null && panel != null) panelRect = panel.GetComponent<RectTransform>();
        targetHeight = panelRect != null ? Mathf.Clamp(panelRect.sizeDelta.y, minPanelHeight, maxPanelHeight) : minPanelHeight;
    }

    private void Update()
    {
        if (!typing) return;

        // Clamped so a browser hiccup doesn't make the text jump.
        elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        int next = Mathf.Min(totalChars, Mathf.FloorToInt(elapsed * charsPerSecond));
        if (next > visible)
        {
            visible = next;
            SetVisibleChars(visible);
            PlayTypeSound();
        }

        if (visible >= totalChars) CompleteTyping();
    }

    private void LateUpdate()
    {
        if (panel == null || panelRect == null || !panel.activeInHierarchy) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        UpdateSide(dt);

        RectTransform parent = PanelParent;
        if (parent == null) return;

        if (placePanel)
        {
            currentY = Mathf.SmoothDamp(currentY, TargetY(parent), ref velocityY, panelSmoothTime, Mathf.Infinity, dt);
            SetLocalY(currentY);
        }

        if (adaptHeight && CanResize)
        {
            Vector2 size = panelRect.sizeDelta;
            size.y = Mathf.SmoothDamp(size.y, targetHeight, ref heightVelocity, panelSmoothTime, Mathf.Infinity, dt);
            panelRect.sizeDelta = size;
        }
    }

    // Enter, numpad Enter or Space. Whoever uses it still has to guard the frame.
    public static bool ContinuePressed()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;

        return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
    }

    // keyName fills the {key} of the text, if it has one.
    public void Show(Sprite portrait, string nameKey, string textKey, bool iconOnRight = false, bool flipIcon = false, string keyName = null)
    {
        bool wasHidden = panel != null && !panel.activeSelf;
        if (wasHidden) panel.SetActive(true);

        CacheLayout();

        if (alphaChanged) SetAlpha(1f);

        string title = string.IsNullOrEmpty(nameKey) ? "" : Localization.Get(nameKey);
        string body = string.IsNullOrEmpty(textKey) ? "" : Localization.Get(textKey);
        if (!string.IsNullOrEmpty(keyName)) body = body.Replace("{key}", keyName);

        SetText(nameText1, title);
        SetText(nameText2, title);
        SetText(bodyText1, body);
        SetText(bodyText2, body);

        if (portraitImage != null)
        {
            portraitImage.sprite = portrait;
            portraitImage.enabled = portrait != null;
        }

        sideTarget = iconOnRight ? 1f : 0f;
        flipTarget = flipIcon ? 1f : 0f;

        RecalculateHeight();
        StartTyping();

        // A panel that just appeared goes straight to its place and side instead of sliding in.
        if (wasHidden || !placed)
        {
            SnapPlacement();
            SnapSide();
        }
    }

    public void Hide()
    {
        typing = false;
        if (panel != null) panel.SetActive(false);
    }

    public void CompleteTyping()
    {
        typing = false;
        SetVisibleChars(99999);
    }

    // The panel goes to the top of its parent instead of the bottom. It slides there smoothly.
    public void SetAtTop(bool value)
    {
        atTop = value;
    }

    // Fades the texts and the portrait, 1 is fully visible. The next Show brings the alpha back.
    public void SetAlpha(float alpha)
    {
        alpha = Mathf.Clamp01(alpha);
        alphaChanged = !Mathf.Approximately(alpha, 1f);

        SetGraphicAlpha(nameText1, alpha);
        SetGraphicAlpha(nameText2, alpha);
        SetGraphicAlpha(bodyText1, alpha);
        SetGraphicAlpha(bodyText2, alpha);
        SetGraphicAlpha(portraitImage, alpha);
    }

    private bool CanResize => Mathf.Approximately(panelRect.anchorMin.y, panelRect.anchorMax.y);

    // Reads the layout once, the first time the box shows. It needs the portrait on its own
    // left anchor and the texts on center anchors, both with the pivot in the middle.
    private void CacheLayout()
    {
        if (layoutCached) return;
        layoutCached = true;

        if (portraitImage != null)
        {
            iconBaseX = portraitImage.rectTransform.anchoredPosition.x;
            iconBaseScaleX = portraitImage.rectTransform.localScale.x;
        }

        textRects = new RectTransform[] { RectOf(nameText1), RectOf(nameText2), RectOf(bodyText1), RectOf(bodyText2) };
        textBaseX = new float[textRects.Length];

        for (int i = 0; i < textRects.Length; i++)
        {
            if (textRects[i] != null) textBaseX[i] = textRects[i].anchoredPosition.x;
        }

        TMP_Text body = Body;
        if (body != null) bodyBaseX = body.rectTransform.anchoredPosition.x;
    }

    private static RectTransform RectOf(TMP_Text text)
    {
        return text != null ? text.rectTransform : null;
    }

    private void SnapSide()
    {
        sideValue = sideTarget;
        flipValue = flipTarget;
        sideVelocity = 0f;
        flipVelocity = 0f;
        ApplySide();
    }

    private void UpdateSide(float dt)
    {
        if (!layoutCached) return;
        if (Mathf.Approximately(sideValue, sideTarget) && Mathf.Approximately(flipValue, flipTarget)) return;

        sideValue = Mathf.SmoothDamp(sideValue, sideTarget, ref sideVelocity, sideSmoothTime, Mathf.Infinity, dt);
        flipValue = Mathf.SmoothDamp(flipValue, flipTarget, ref flipVelocity, sideSmoothTime, Mathf.Infinity, dt);

        if (Mathf.Abs(sideValue - sideTarget) < 0.001f)
        {
            sideValue = sideTarget;
            sideVelocity = 0f;
        }

        if (Mathf.Abs(flipValue - flipTarget) < 0.001f)
        {
            flipValue = flipTarget;
            flipVelocity = 0f;
        }

        ApplySide();
    }

    // The swapped layout is the normal one mirrored around the center of the panel,
    // except the texts, which only move together so they keep reading left to right.
    private void ApplySide()
    {
        float width = panelRect.rect.width;

        if (portraitImage != null)
        {
            RectTransform icon = portraitImage.rectTransform;
            float rightX = -iconBaseX - 2f * (icon.anchorMin.x - 0.5f) * width;

            Vector2 position = icon.anchoredPosition;
            position.x = Mathf.Lerp(iconBaseX, rightX, sideValue);
            icon.anchoredPosition = position;

            // The flip passes through zero width, so it turns around instead of popping.
            Vector3 scale = icon.localScale;
            scale.x = iconBaseScaleX * Mathf.Lerp(1f, -1f, flipValue);
            icon.localScale = scale;
        }

        float shift = 0f;
        TMP_Text body = Body;
        if (body != null)
        {
            float bodyCenter = (body.rectTransform.anchorMin.x - 0.5f) * width + bodyBaseX;
            shift = (-2f * bodyCenter + swappedTextOffset) * sideValue;
        }

        for (int i = 0; i < textRects.Length; i++)
        {
            if (textRects[i] == null) continue;

            Vector2 position = textRects[i].anchoredPosition;
            position.x = textBaseX[i] + shift;
            textRects[i].anchoredPosition = position;
        }
    }

    private float TargetY(RectTransform parent)
    {
        Rect area = parent.rect;
        return atTop ? area.yMax - panelTopOffset : area.yMin + panelBottomOffset;
    }

    private void SetLocalY(float localY)
    {
        Vector3 localPos = panelRect.localPosition;
        float pivotOffset = (panelRect.pivot.y - 0.5f) * panelRect.rect.height;
        localPos.y = localY + pivotOffset;
        panelRect.localPosition = localPos;
    }

    private void SnapPlacement()
    {
        RectTransform parent = PanelParent;
        if (panelRect == null || parent == null) return;

        placed = true;
        velocityY = 0f;
        heightVelocity = 0f;

        if (placePanel)
        {
            currentY = TargetY(parent);
            SetLocalY(currentY);
        }

        if (adaptHeight && CanResize)
        {
            Vector2 size = panelRect.sizeDelta;
            size.y = targetHeight;
            panelRect.sizeDelta = size;
        }
    }

    private void RecalculateHeight()
    {
        TMP_Text body = Body;
        if (!adaptHeight || panelRect == null || body == null) return;

        float width = body.rectTransform.rect.width;
        if (width <= 1f) width = Mathf.Max(200f, panelRect.rect.width - 120f);

        float preferred = body.GetPreferredValues(body.text, width, 0f).y;
        targetHeight = Mathf.Clamp(preferred + heightPadding, minPanelHeight, maxPanelHeight);
    }

    private void StartTyping()
    {
        TMP_Text body = Body;
        totalChars = 0;

        if (body != null)
        {
            body.ForceMeshUpdate();
            totalChars = body.textInfo.characterCount;
        }

        if (charsPerSecond <= 0f || totalChars <= 0 || !isActiveAndEnabled)
        {
            CompleteTyping();
            return;
        }

        elapsed = 0f;
        visible = 0;
        lastSoundChar = 0;
        typing = true;
        SetVisibleChars(0);
    }

    private void PlayTypeSound()
    {
        if (audioSource == null || typeSound == null) return;
        if (visible - lastSoundChar < soundEveryNChars) return;

        lastSoundChar = visible;
        if (IsSpace(visible - 1)) return;

        audioSource.pitch = Random.Range(pitchVariation.x, pitchVariation.y);
        audioSource.PlayOneShot(typeSound);
    }

    private bool IsSpace(int charIndex)
    {
        TMP_Text body = Body;
        if (body == null) return false;

        TMP_TextInfo info = body.textInfo;
        if (charIndex < 0 || charIndex >= info.characterCount) return false;

        return char.IsWhiteSpace(info.characterInfo[charIndex].character);
    }

    private void SetVisibleChars(int count)
    {
        if (bodyText1 != null) bodyText1.maxVisibleCharacters = count;
        if (bodyText2 != null) bodyText2.maxVisibleCharacters = count;
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }

    private static void SetGraphicAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null) return;

        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }
}