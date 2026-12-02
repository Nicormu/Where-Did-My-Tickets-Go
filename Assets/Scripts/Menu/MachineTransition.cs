using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MachineTransition : MonoBehaviour
{
    [SerializeField] private float zoomDuration = 0.6f;
    [SerializeField] private float zoomScale = 2.5f;
    [SerializeField] private PanelFade fadePanel;

    public static bool ShouldZoomOut { get; set; }
    public static string LastMachineId { get; set; } = string.Empty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ShouldZoomOut = false;
        LastMachineId = string.Empty;
    }

    public void PlayZoomIn(RectTransform slotRect, string machineId, string sceneName)
    {
        StartCoroutine(ZoomInRoutine(slotRect, machineId, sceneName));
    }

    public void PlayZoomOut(RectTransform slotRect, System.Action onFinished)
    {
        StartCoroutine(ZoomOutRoutine(slotRect, onFinished));
    }

    private IEnumerator ZoomInRoutine(RectTransform slotRect, string machineId, string sceneName)
    {
        float elapsed = 0f;
        Vector2 startPos = slotRect.anchoredPosition;
        Vector3 startScale = slotRect.localScale;
        Vector2 targetPos = Vector2.zero;
        Vector3 targetScale = Vector3.one * zoomScale;

        slotRect.SetAsLastSibling();

        if (fadePanel != null)
        {
            fadePanel.gameObject.SetActive(false);
            fadePanel.gameObject.SetActive(true);
        }

        while (elapsed < zoomDuration)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            elapsed += dt;

            float t = Mathf.Clamp01(elapsed / zoomDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            slotRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, smoothT);
            slotRect.localScale = Vector3.Lerp(startScale, targetScale, smoothT);

            yield return null;
        }

        LastMachineId = machineId;
        ShouldZoomOut = true;
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator ZoomOutRoutine(RectTransform slotRect, System.Action onFinished)
    {
        float elapsed = 0f;
        Vector2 targetPos = slotRect.anchoredPosition;
        Vector3 targetScale = slotRect.localScale;
        Vector2 startPos = Vector2.zero;
        Vector3 startScale = Vector3.one * zoomScale;

        slotRect.anchoredPosition = startPos;
        slotRect.localScale = startScale;
        slotRect.SetAsLastSibling();

        if (fadePanel != null)
        {
            fadePanel.gameObject.SetActive(true);
            CanvasGroup cg = fadePanel.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            fadePanel.FadeOut();
        }

        while (elapsed < zoomDuration)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            elapsed += dt;

            float t = Mathf.Clamp01(elapsed / zoomDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            slotRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, smoothT);
            slotRect.localScale = Vector3.Lerp(startScale, targetScale, smoothT);

            yield return null;
        }

        slotRect.anchoredPosition = targetPos;
        slotRect.localScale = targetScale;

        if (onFinished != null) onFinished();
    }
}