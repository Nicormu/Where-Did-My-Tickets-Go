using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AchievementRow : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText1;
    [SerializeField] private TMP_Text titleText2;
    [SerializeField] private TMP_Text descriptionText1;
    [SerializeField] private TMP_Text descriptionText2;

    // The glow behind the icon. It shows for special achievements, locked or not.
    [Header("Special (optional)")]
    [SerializeField] private GameObject shine;

    // Only Title Text 1 changes color, so Title Text 2 can stay as the border or shadow.
    [Header("Locked")]
    [SerializeField] private Color lockedIconColor = Color.black;
    [SerializeField] private Color lockedTitleColor = new Color(0.4f, 0.4f, 0.4f, 1f);

    [Header("Unlocked")]
    [SerializeField] private Color unlockedIconColor = Color.white;
    [SerializeField] private Color unlockedTitleColor = Color.white;

    [Header("Secret")]
    [SerializeField] private string secretDescription = "????";

    private AchievementData achievement;

    public void Setup(AchievementData data)
    {
        achievement = data;
        Refresh();
    }

    // The texts are set every time, so a language change shows up the next time the panel opens.
    public void Refresh()
    {
        if (achievement == null) return;

        bool unlocked = Achievements.IsUnlocked(achievement);

        string title = Localization.Get(achievement.NameKey);
        string description = achievement.IsSecret && !unlocked
            ? secretDescription
            : Localization.Get(achievement.DescriptionKey);

        SetText(titleText1, title);
        SetText(titleText2, title);
        SetText(descriptionText1, description);
        SetText(descriptionText2, description);

        if (titleText1 != null) titleText1.color = unlocked ? unlockedTitleColor : lockedTitleColor;

        if (iconImage != null)
        {
            iconImage.sprite = achievement.Icon;
            iconImage.color = unlocked ? unlockedIconColor : lockedIconColor;
        }

        if (shine != null) shine.SetActive(achievement.IsSpecial);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}