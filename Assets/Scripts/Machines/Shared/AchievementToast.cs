using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The little banner that shows when an achievement is unlocked. This script has to sit on an
// object that stays active, because the banner itself is turned off while it waits.
public class AchievementToast : MonoBehaviour
{
    private enum Phase { Hidden, FadingIn, Showing, FadingOut }

    [Header("Pieces")]
    [SerializeField] private GameObject toast;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText1;
    [SerializeField] private TMP_Text titleText2;
    [SerializeField] private TMP_Text descriptionText1;
    [SerializeField] private TMP_Text descriptionText2;

    [Header("Timing (seconds)")]
    [SerializeField] private float fadeTime = 0.3f;
    [SerializeField] private float showTime = 3f;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip unlockClip;

    private readonly Queue<AchievementData> pending = new Queue<AchievementData>();
    private Phase phase = Phase.Hidden;
    private float timer;

    private void OnValidate()
    {
        fadeTime = Mathf.Max(0.01f, fadeTime);
        showTime = Mathf.Max(0f, showTime);
        if (group == null && toast != null) group = toast.GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        if (group == null && toast != null) group = toast.GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        toast.SetActive(false);
        Achievements.Unlocked += OnUnlocked;
    }

    private void OnDestroy()
    {
        Achievements.Unlocked -= OnUnlocked;
    }

    private void Update()
    {
        if (phase == Phase.Hidden) return;

        // Clamped so a browser hiccup doesn't make the fade jump.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        if (phase == Phase.FadingIn)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, dt / fadeTime);
            if (Mathf.Approximately(group.alpha, 1f))
            {
                phase = Phase.Showing;
                timer = 0f;
            }
        }
        else if (phase == Phase.Showing)
        {
            timer += dt;
            if (timer >= showTime) phase = Phase.FadingOut;
        }
        else
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 0f, dt / fadeTime);
            if (Mathf.Approximately(group.alpha, 0f)) ShowNext();
        }
    }

    // If several unlock together, they show one after the other.
    private void OnUnlocked(AchievementData achievement)
    {
        pending.Enqueue(achievement);
        if (phase == Phase.Hidden) ShowNext();
    }

    private void ShowNext()
    {
        if (pending.Count == 0)
        {
            phase = Phase.Hidden;
            toast.SetActive(false);
            return;
        }

        AchievementData achievement = pending.Dequeue();

        string title = Localization.Get(achievement.NameKey);
        string description = Localization.Get(achievement.DescriptionKey);

        SetText(titleText1, title);
        SetText(titleText2, title);
        SetText(descriptionText1, description);
        SetText(descriptionText2, description);

        if (iconImage != null) iconImage.sprite = achievement.Icon;

        group.alpha = 0f;
        toast.SetActive(true);
        phase = Phase.FadingIn;
        timer = 0f;

        SfxPlayer.Play(unlockClip);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}