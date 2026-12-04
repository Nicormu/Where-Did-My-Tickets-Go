using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MachineProgressRow : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Slider progressBar;

    [Header("Texts")]
    [SerializeField] private TMP_Text nameText1;
    [SerializeField] private TMP_Text nameText2;
    [SerializeField] private TMP_Text countText1;
    [SerializeField] private TMP_Text countText2;

    private readonly List<AchievementData> counted = new List<AchievementData>();

    private void OnValidate()
    {
        if (progressBar == null) progressBar = GetComponentInChildren<Slider>(true);
    }

    // The bar only shows progress, so the player can't drag it.
    private void Awake()
    {
        if (progressBar == null) return;

        progressBar.minValue = 0f;
        progressBar.wholeNumbers = true;
        progressBar.interactable = false;
    }

    public void Setup(MachineData machine)
    {
        SetText(nameText1, machine.DisplayName);
        SetText(nameText2, machine.DisplayName);

        counted.Clear();
        if (machine.Achievements != null)
        {
            foreach (AchievementData achievement in machine.Achievements)
            {
                if (achievement != null) counted.Add(achievement);
            }
        }

        if (progressBar != null) progressBar.maxValue = Mathf.Max(1, counted.Count);
    }

    public void Show(ProfileData profile)
    {
        if (profile == null) return;

        int unlocked = 0;
        foreach (AchievementData achievement in counted)
        {
            if (profile.IsUnlocked(achievement)) unlocked++;
        }

        if (progressBar != null) progressBar.value = unlocked;

        string count = unlocked + "/" + counted.Count;
        SetText(countText1, count);
        SetText(countText2, count);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}