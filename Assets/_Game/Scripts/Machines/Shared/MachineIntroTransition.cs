using UnityEngine;

public class MachineIntroTransition : MonoBehaviour
{
    [SerializeField] private PanelFade fadePanel;

    private void Start()
    {
        if (fadePanel != null)
        {
            fadePanel.gameObject.SetActive(true);
            CanvasGroup cg = fadePanel.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            fadePanel.FadeOut();
        }
    }
}