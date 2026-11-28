using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class MachineTutorial : MonoBehaviour, IPointerClickHandler
{
    [Header("Pieces")]
    [SerializeField] private MachineSceneController controller;
    [SerializeField] private PanelFade panelFade;
    [SerializeField] private CanvasGroup canvasGroup;

    private const string SeenKey = "tutorial_";

    private Action onClosed;
    private bool open;
    private int lastActionFrame = -1;

    private string PrefsKey
    {
        get
        {
            string id = controller != null && controller.Machine != null ? controller.Machine.Id : "";
            return SeenKey + id;
        }
    }

    private void OnValidate()
    {
        if (panelFade == null) panelFade = GetComponent<PanelFade>();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
    }

    public void ShowIfNeeded(Action onFinished)
    {
        if (PlayerPrefs.GetInt(PrefsKey, 0) == 1)
        {
            onFinished?.Invoke();
            return;
        }

        onClosed = onFinished;
        open = true;
        gameObject.SetActive(true);

        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!open || Time.frameCount == lastActionFrame) return;
        lastActionFrame = Time.frameCount;

        open = false;
        PlayerPrefs.SetInt(PrefsKey, 1);
        SaveData.SaveNow();

        Action callback = onClosed;
        onClosed = null;

        if (panelFade == null)
        {
            gameObject.SetActive(false);
            callback?.Invoke();
            return;
        }

        panelFade.FadeOut(callback);
    }
}