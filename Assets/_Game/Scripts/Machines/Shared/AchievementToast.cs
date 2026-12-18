using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The little banner that shows when an achievement is unlocked. This script has to sit on an
// object that stays active, because the banner itself is turned off while it waits.
public class AchievementToast : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private GameObject toast;
    [SerializeField] private SlideFromTop slide;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText1;
    [SerializeField] private TMP_Text titleText2;
    [SerializeField] private TMP_Text descriptionText1;
    [SerializeField] private TMP_Text descriptionText2;

    [Header("Timing (seconds)")]
    [SerializeField] private float showTime = 3f;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip unlockClip;

    private readonly Queue<AchievementData> pending = new Queue<AchievementData>();
    private bool busy;
    private bool leaving;
    private float timer;

    private void OnValidate()
    {
        showTime = Mathf.Max(0f, showTime);
        if (slide == null && toast != null) slide = toast.GetComponent<SlideFromTop>();
    }

    private void Awake()
    {
        if (slide == null && toast != null) slide = toast.GetComponent<SlideFromTop>();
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
        if (!busy || leaving || slide.IsMoving) return;

        // Clamped so a browser hiccup doesn't cut the banner short.
        timer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        if (timer < showTime) return;

        leaving = true;
        slide.Out(ShowNext);
    }

    // If several unlock together, they show one after the other.
    private void OnUnlocked(AchievementData achievement)
    {
        pending.Enqueue(achievement);
        if (!busy) ShowNext();
    }

    private void ShowNext()
    {
        if (pending.Count == 0)
        {
            busy = false;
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

        toast.SetActive(true);
        slide.In();

        busy = true;
        leaving = false;
        timer = 0f;

        SfxPlayer.Play(unlockClip);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}