using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class RunSummary : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballRun run;
    [SerializeField] private MenuNavigator navigator;
    [SerializeField] private PanelFade panelFade;
    [SerializeField] private GameObject panel;
    [SerializeField] private CountUpText ticketsCounter1;
    [SerializeField] private CountUpText ticketsCounter2;

    [Header("Buttons")]
    [SerializeField] private Button returnButton;
    [SerializeField] private Button actionButton;

    [Header("Texts")]
    [SerializeField] private TMP_Text titleText1;
    [SerializeField] private TMP_Text titleText2;
    [SerializeField] private TMP_Text actionLabel1;
    [SerializeField] private TMP_Text actionLabel2;
    [SerializeField] private TMP_Text roundsText1;
    [SerializeField] private TMP_Text roundsText2;
    [SerializeField] private TMP_Text scoreText1;
    [SerializeField] private TMP_Text scoreText2;
    [SerializeField] private TMP_Text ballsText1;
    [SerializeField] private TMP_Text ballsText2;
    [SerializeField] private TMP_Text walletText1;
    [SerializeField] private TMP_Text walletText2;

    [Header("Localization keys")]
    [SerializeField] private string wonTitleKey = "summary.won";
    [SerializeField] private string lostTitleKey = "summary.lost";
    [SerializeField] private string endlessOverTitleKey = "summary.endless_over";
    [SerializeField] private string endlessButtonKey = "summary.endless";
    [SerializeField] private string playAgainKey = "summary.play_again";

    private PinballRun.RunResult result;
    private bool open;
    private bool locked;
    private int lastActionFrame = -1;
    private int unlockedFrame = -1;

    private void OnValidate()
    {
        if (panelFade == null && panel != null) panelFade = panel.GetComponent<PanelFade>();
        if (navigator == null && panel != null) navigator = panel.GetComponentInChildren<MenuNavigator>(true);
    }

    private void Start()
    {
        panel.SetActive(false);

        run.RunEnded += OnRunEnded;
        returnButton.onClick.AddListener(OnReturnClicked);
        actionButton.onClick.AddListener(OnActionClicked);
    }

    private void OnDestroy()
    {
        if (run != null) run.RunEnded -= OnRunEnded;
        returnButton.onClick.RemoveListener(OnReturnClicked);
        actionButton.onClick.RemoveListener(OnActionClicked);
    }

    private void Update()
    {
        if (!open) return;

        if (locked)
        {
            // The buttons wait for the tickets to finish counting.
            if (ticketsCounter1 != null && ticketsCounter1.IsCounting) return;
            if (ticketsCounter2 != null && ticketsCounter2.IsCounting) return;

            locked = false;
            unlockedFrame = Time.frameCount;
            navigator.SetActive(true);
            return;
        }

        KeepSelection();
    }

    private void OnRunEnded(PinballRun.RunResult newResult)
    {
        result = newResult;
        open = true;
        locked = true;

        ShowTexts();
        panel.SetActive(true);

        // The cursor stays off until the count ends, so an early Enter can't press anything.
        navigator.SetActive(false);
        if (ticketsCounter1 != null) ticketsCounter1.Play(0, result.Tickets);
        if (ticketsCounter2 != null) ticketsCounter2.Play(0, result.Tickets);
    }

    private void ShowTexts()
    {
        string titleKey = result.Won ? wonTitleKey : (result.Endless ? endlessOverTitleKey : lostTitleKey);
        if (titleText1 != null) titleText1.text = Localization.Get(titleKey);
        if (titleText2 != null) titleText2.text = Localization.Get(titleKey);

        string action = Localization.Get(result.CanGoEndless ? endlessButtonKey : playAgainKey);
        if (actionLabel1 != null) actionLabel1.text = action;
        if (actionLabel2 != null) actionLabel2.text = action;

        if (roundsText1 != null) roundsText1.text = result.RoundsCleared.ToString();
        if (roundsText2 != null) roundsText2.text = result.RoundsCleared.ToString();
        if (scoreText1 != null) scoreText1.text = result.TotalScore.ToString();
        if (scoreText2 != null) scoreText2.text = result.TotalScore.ToString();
        if (ballsText1 != null) ballsText1.text = result.BallsLeft.ToString();
        if (ballsText2 != null) ballsText2.text = result.BallsLeft.ToString();
        if (walletText1 != null) walletText1.text = result.Wallet.ToString();
        if (walletText2 != null) walletText2.text = result.Wallet.ToString();
    }

    // Clicking on an empty spot clears the selection, so the buttons would stop highlighting.
    private void KeepSelection()
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != null) return;

        navigator.SelectIndex(navigator.CurrentIndex, false);
    }

    // Enter can reach a button twice in the same frame (MenuNavigator.Confirm and the EventSystem Submit).
    // Only the first action of a frame counts, and none in the frame the cursor turned on.
    private bool CanAct()
    {
        if (!open || locked) return false;
        if (Time.frameCount == unlockedFrame || Time.frameCount == lastActionFrame) return false;
        if (panelFade != null && panelFade.IsClosing) return false;

        lastActionFrame = Time.frameCount;
        return true;
    }

    private void OnReturnClicked()
    {
        if (!CanAct()) return;

        Close(run.Return);
    }

    private void OnActionClicked()
    {
        if (!CanAct()) return;

        if (result.CanGoEndless) Close(run.GoEndless);
        else Close(run.PlayAgain);
    }

    private void Close(System.Action then)
    {
        open = false;

        if (panelFade == null)
        {
            panel.SetActive(false);
            then();
            return;
        }

        panelFade.FadeOut(then);
    }
}