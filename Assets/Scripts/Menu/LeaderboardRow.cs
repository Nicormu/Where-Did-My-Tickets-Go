using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LeaderboardRow : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Button button;

    [Header("Texts")]
    [SerializeField] private TMP_Text rankText1;
    [SerializeField] private TMP_Text rankText2;
    [SerializeField] private TMP_Text nameText1;
    [SerializeField] private TMP_Text nameText2;
    [SerializeField] private TMP_Text earnedText1;
    [SerializeField] private TMP_Text earnedText2;

    private LeaderboardService.Entry entry;
    private System.Action<LeaderboardService.Entry> onClicked;

    private void OnValidate()
    {
        if (button == null) button = GetComponent<Button>();
    }

    private void Start()
    {
        button.onClick.AddListener(OnClicked);
    }

    private void OnDestroy()
    {
        button.onClick.RemoveListener(OnClicked);
    }

    public void Setup(int rank, LeaderboardService.Entry data, System.Action<LeaderboardService.Entry> clicked)
    {
        entry = data;
        onClicked = clicked;

        SetText(rankText1, rank.ToString());
        SetText(rankText2, rank.ToString());
        SetText(nameText1, data.username);
        SetText(nameText2, data.username);
        SetText(earnedText1, data.earned.ToString());
        SetText(earnedText2, data.earned.ToString());
    }

    private void OnClicked()
    {
        if (onClicked != null) onClicked(entry);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}