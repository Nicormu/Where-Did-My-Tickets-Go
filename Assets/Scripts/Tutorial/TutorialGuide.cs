using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class TutorialGuide : MonoBehaviour
{
    private enum Phase { Off, Talking, Acting }

    [Header("Pieces")]
    [SerializeField] private TutorialData data;
    [SerializeField] private TutorialSpotlight spotlight;
    [SerializeField] private PanelFade fadePanel;
    [SerializeField] private GameObject panel;
    [SerializeField] private Image portraitImage;

    [Header("Panel Smooth Movement & Adaptive Height")]
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private float panelBottomOffset = 180f;
    [SerializeField] private float panelTopOffset = 180f;
    [SerializeField] private float minPanelHeight = 160f;
    [SerializeField] private float maxPanelHeight = 280f;
    [SerializeField] private float heightPadding = 60f;
    [SerializeField] private float panelSmoothTime = 0.18f;

    [Header("Typewriter & Audio")]
    [SerializeField] private float charsPerSecond = 45f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip typeSound;
    [SerializeField] private int soundEveryNChars = 2;
    [SerializeField] private Vector2 pitchVariation = new Vector2(0.95f, 1.05f);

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

    private float targetPanelY;
    private float currentPanelY;
    private float panelVelocityY;
    private float targetPanelHeight;
    private float panelHeightVelocity;

    private Coroutine typingCoroutine;
    private bool isTyping;
    private int totalBodyChars;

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

    private void OnValidate()
    {
        if (spotlight == null) spotlight = GetComponentInChildren<TutorialSpotlight>(true);
        if (panel != null && panelRect == null) panelRect = panel.GetComponent<RectTransform>();
        minPanelHeight = Mathf.Max(50f, minPanelHeight);
        maxPanelHeight = Mathf.Max(minPanelHeight, maxPanelHeight);
    }

    private void Start()
    {
        if (panel != null && panelRect == null) panelRect = panel.GetComponent<RectTransform>();
        targetPanelHeight = panelRect != null ? Mathf.Clamp(panelRect.sizeDelta.y, minPanelHeight, maxPanelHeight) : minPanelHeight;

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
        ClearTargetHighlight();
        ClearPanelSorting();
        SetFadePanelRaycasts(false);
        continueButton.onClick.RemoveListener(OnContinueClicked);
        skipButton.onClick.RemoveListener(OnSkipClicked);
    }

    private void Update()
    {
        index = TutorialSave.Step;
        if (TutorialSave.Done || index >= data.Count)
        {
            Finish();
            return;
        }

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

            TutorialData.Place? current = CurrentPlace();
            if (current.HasValue && current.Value != step.place)
            {
                phase = Phase.Off;
                HideUi();
            }

            return;
        }

        if (CurrentPlace() == step.place) Open();
    }

    private void LateUpdate()
    {
        if (phase == Phase.Off) return;

        TutorialData.Step step = data.Get(index);
        bool clicksThrough = phase == Phase.Acting;

        if (!spotlightOn || (overriddenTargetCanvas == null && !string.IsNullOrEmpty(step.targetId)))
        {
            ShowSpotlight(step, clicksThrough);
        }

        UpdatePanelPositionAndHeight();

        if (phase != Phase.Acting) return;

        TutorialTarget target = TutorialTarget.Find(step.targetId);
        if (target == null) return;

        if (target.Navigator != null)
        {
            if (target.Navigator.CurrentIndex != target.MenuIndex) target.Navigator.SelectIndex(target.MenuIndex, false);
            return;
        }
    }

    private float GetTargetLocalYInParent(RectTransform parentRect)
    {
        bool placeAtTop = false;

        if (index < data.Count)
        {
            string tid = data.Get(index).targetId;
            TutorialTarget target = TutorialTarget.Find(tid);

            if (target != null && target.Rect != null)
            {
                target.Rect.GetWorldCorners(worldCorners);
                Vector3 worldCenter = (worldCorners[0] + worldCorners[2]) * 0.5f;
                Vector2 localTargetPos = parentRect.InverseTransformPoint(worldCenter);

                Rect pRect = parentRect.rect;
                if (pRect.height > 0.001f)
                {
                    float normY = (localTargetPos.y - pRect.yMin) / pRect.height;
                    placeAtTop = normY < 0.5f;
                }
            }
        }

        Rect area = parentRect.rect;
        float bottomY = area.yMin + panelBottomOffset;
        float topY = area.yMax - panelTopOffset;

        return placeAtTop ? topY : bottomY;
    }

    private void RecalculateTargetPanelHeight()
    {
        float preferred = 0f;
        if (bodyText1 != null)
        {
            float width = bodyText1.rectTransform.rect.width;
            if (width <= 1f && panelRect != null) width = Mathf.Max(200f, panelRect.rect.width - 120f);
            preferred = bodyText1.GetPreferredValues(bodyText1.text, width, 0f).y;
        }
        else if (bodyText2 != null)
        {
            float width = bodyText2.rectTransform.rect.width;
            if (width <= 1f && panelRect != null) width = Mathf.Max(200f, panelRect.rect.width - 120f);
            preferred = bodyText2.GetPreferredValues(bodyText2.text, width, 0f).y;
        }

        targetPanelHeight = Mathf.Clamp(preferred + heightPadding, minPanelHeight, maxPanelHeight);
    }

    private void UpdatePanelPositionAndHeight()
    {
        if (panelRect == null) return;

        RectTransform parentRect = panelRect.parent as RectTransform;
        if (parentRect == null) return;

        targetPanelY = GetTargetLocalYInParent(parentRect);
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        currentPanelY = Mathf.SmoothDamp(currentPanelY, targetPanelY, ref panelVelocityY, panelSmoothTime, Mathf.Infinity, dt);
        SetPanelLocalY(parentRect, currentPanelY);

        if (Mathf.Approximately(panelRect.anchorMin.y, panelRect.anchorMax.y))
        {
            Vector2 size = panelRect.sizeDelta;
            size.y = Mathf.SmoothDamp(size.y, targetPanelHeight, ref panelHeightVelocity, panelSmoothTime, Mathf.Infinity, dt);
            panelRect.sizeDelta = size;
        }
    }

    private void SnapPanelPositionAndHeight()
    {
        if (panelRect == null) return;

        RectTransform parentRect = panelRect.parent as RectTransform;
        if (parentRect == null) return;

        targetPanelY = GetTargetLocalYInParent(parentRect);
        currentPanelY = targetPanelY;
        panelVelocityY = 0f;
        panelHeightVelocity = 0f;

        SetPanelLocalY(parentRect, currentPanelY);

        if (Mathf.Approximately(panelRect.anchorMin.y, panelRect.anchorMax.y))
        {
            Vector2 size = panelRect.sizeDelta;
            size.y = targetPanelHeight;
            panelRect.sizeDelta = size;
        }
    }

    private void SetPanelLocalY(RectTransform parentRect, float localY)
    {
        Vector3 localPos = panelRect.localPosition;
        float pivotOffset = (panelRect.pivot.y - 0.5f) * panelRect.rect.height;
        localPos.y = localY + pivotOffset;
        panelRect.localPosition = localPos;
    }

    private TutorialData.Place? CurrentPlace()
    {
        if (menu != null)
        {
            switch (menu.CurrentState)
            {
                case MenuController.State.Menu: return TutorialData.Place.Menu;
                case MenuController.State.Selecting: return TutorialData.Place.Selector;
                case MenuController.State.Tutorial:
                    return index < data.Count ? data.Get(index).place : (TutorialData.Place?)null;
                default: return null;
            }
        }

        if (machineScene != null)
        {
            if (machineScene.CurrentState == MachineSceneController.State.Shop
                || machineScene.CurrentState == MachineSceneController.State.Tutorial)
            {
                return TutorialData.Place.Machine;
            }
        }

        return null;
    }

    private bool IsDone(TutorialData.Finish finish)
    {
        switch (finish)
        {
            case TutorialData.Finish.PlayPressed:
                return menu != null && (menu.CurrentState == MenuController.State.Sliding || menu.CurrentState == MenuController.State.Selecting);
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

        if (step.finish != TutorialData.Finish.Click && IsDone(step.finish))
        {
            Advance();
            return;
        }

        bool talking = step.finish == TutorialData.Finish.Click;
        openedFrame = Time.frameCount;

        bool wasInactive = !panel.activeSelf;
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

        ShowTexts(step);
        RecalculateTargetPanelHeight();
        ShowSpotlight(step, !talking);

        if (wasInactive) SnapPanelPositionAndHeight();
    }

    private void Advance()
    {
        StopTyping();
        ClearTargetHighlight();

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

        if (CurrentPlace() == data.Get(index).place) Open();
        else HideUi();
    }

    private void Finish()
    {
        StopTyping();
        ClearTargetHighlight();
        ClearPanelSorting();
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

        StartTyping(body);
    }

    private void StartTyping(string body)
    {
        StopTyping();

        if (bodyText1 != null)
        {
            bodyText1.ForceMeshUpdate();
            totalBodyChars = bodyText1.textInfo.characterCount;
        }
        else if (bodyText2 != null)
        {
            bodyText2.ForceMeshUpdate();
            totalBodyChars = bodyText2.textInfo.characterCount;
        }
        else
        {
            totalBodyChars = body != null ? body.Length : 0;
        }

        if (charsPerSecond <= 0f || totalBodyChars <= 0 || !gameObject.activeInHierarchy)
        {
            SetVisibleChars(99999);
            isTyping = false;
            return;
        }

        typingCoroutine = StartCoroutine(TypeRoutine());
    }

    private IEnumerator TypeRoutine()
    {
        isTyping = true;
        SetVisibleChars(0);

        float elapsed = 0f;
        int visible = 0;
        int lastSoundChar = 0;

        while (visible < totalBodyChars)
        {
            elapsed += Time.unscaledDeltaTime;
            int nextVisible = Mathf.Min(totalBodyChars, Mathf.FloorToInt(elapsed * charsPerSecond));

            if (nextVisible > visible)
            {
                visible = nextVisible;
                SetVisibleChars(visible);

                if (audioSource != null && typeSound != null && visible - lastSoundChar >= Mathf.Max(1, soundEveryNChars))
                {
                    lastSoundChar = visible;
                    audioSource.pitch = Random.Range(pitchVariation.x, pitchVariation.y);
                    audioSource.PlayOneShot(typeSound);
                }
            }

            yield return null;
        }

        SetVisibleChars(99999);
        isTyping = false;
        typingCoroutine = null;
    }

    private void CompleteTypingImmediately()
    {
        StopTyping();
        SetVisibleChars(99999);
    }

    private void StopTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
        isTyping = false;
    }

    private void SetVisibleChars(int count)
    {
        if (bodyText1 != null) bodyText1.maxVisibleCharacters = count;
        if (bodyText2 != null) bodyText2.maxVisibleCharacters = count;
    }

    private void ShowSpotlight(TutorialData.Step step, bool clicksThrough)
    {
        ClearTargetHighlight();

        bool hasTargetId = !string.IsNullOrEmpty(step.targetId);
        TutorialTarget target = hasTargetId ? TutorialTarget.Find(step.targetId) : null;

        if (target == null && hasTargetId && warnedTarget != step.targetId)
        {
            warnedTarget = step.targetId;
            Debug.LogWarning("TutorialGuide: no active target with the id " + step.targetId + ".");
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
            // En Acting no queremos que el fadePanel bloquee los clics del mouse al botón resaltado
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
        // Si el objeto conserva un Canvas, Su GraphicRaycaster DEBE seguir activo para que el mouse funcione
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

        // Cualquier sub-Canvas necesita siempre un GraphicRaycaster activo para recibir clics de mouse
        addedTargetRaycaster = targetObj.GetComponent<GraphicRaycaster>();
        if (addedTargetRaycaster == null)
        {
            addedTargetRaycaster = targetObj.AddComponent<GraphicRaycaster>();
        }
        addedTargetRaycaster.enabled = true;
    }

    private void ClearTargetHighlight()
    {
        // Mantenemos addedTargetRaycaster.enabled = true porque el componente Canvas sigue en el objeto;
        // si se apaga el GraphicRaycaster mientras existe un Canvas en el objeto, el mouse deja de detectarlo.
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
        StopTyping();
        ClearTargetHighlight();
        ClearPanelSorting();
        if (panel != null) panel.SetActive(false);
        HideFadePanel();
        if (spotlight != null) spotlight.Hide();
        spotlightOn = false;
    }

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

        if (isTyping)
        {
            CompleteTypingImmediately();
            return;
        }

        Advance();
    }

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