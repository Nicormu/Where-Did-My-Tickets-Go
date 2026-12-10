using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MachineProgressRow : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private Slider progressBar;
    [SerializeField] private Image fillImage;

    // The bar looks like platinum when the player has this machine's Platinum.
    [Header("Platinum (optional)")]
    [SerializeField] private Material platinumMaterial;

    [Header("Texts")]
    [SerializeField] private TMP_Text nameText1;
    [SerializeField] private TMP_Text nameText2;
    [SerializeField] private TMP_Text countText1;
    [SerializeField] private TMP_Text countText2;

    private static readonly int TimeId = Shader.PropertyToID("_ShineTime");

    private readonly List<AchievementData> counted = new List<AchievementData>();
    private Material platinumInstance;
    private Material originalMaterial;
    private bool platinumOn;
    private float shineTime;

    private void OnValidate()
    {
        if (progressBar == null) progressBar = GetComponentInChildren<Slider>(true);
        if (fillImage == null && progressBar != null && progressBar.fillRect != null)
        {
            fillImage = progressBar.fillRect.GetComponent<Image>();
        }
    }

    // The bar only shows progress, so the player can't drag it.
    private void Awake()
    {
        if (fillImage == null && progressBar != null && progressBar.fillRect != null)
        {
            fillImage = progressBar.fillRect.GetComponent<Image>();
        }

        if (fillImage != null) originalMaterial = fillImage.material;

        if (progressBar == null) return;

        progressBar.minValue = 0f;
        progressBar.wholeNumbers = true;
        progressBar.interactable = false;
    }

    private void OnDestroy()
    {
        if (platinumInstance != null) Destroy(platinumInstance);
    }

    private void Update()
    {
        if (!platinumOn || platinumInstance == null) return;

        // Clamped so a browser hiccup doesn't make the shine jump.
        shineTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        platinumInstance.SetFloat(TimeId, shineTime);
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
        bool platinum = false;

        foreach (AchievementData achievement in counted)
        {
            if (!profile.IsUnlocked(achievement)) continue;

            unlocked++;
            if (achievement.Kind == AchievementData.Trigger.Platinum) platinum = true;
        }

        if (progressBar != null) progressBar.value = unlocked;

        string count = unlocked + "/" + counted.Count;
        SetText(countText1, count);
        SetText(countText2, count);

        SetPlatinum(platinum);
    }

    // Swaps the fill material. Without the Platinum the bar keeps the one it had.
    private void SetPlatinum(bool on)
    {
        if (fillImage == null || platinumMaterial == null || on == platinumOn) return;

        platinumOn = on;

        if (on)
        {
            if (platinumInstance == null)
            {
                platinumInstance = new Material(platinumMaterial);
                shineTime = Random.Range(0f, 100f);
            }

            fillImage.material = platinumInstance;
        }
        else
        {
            fillImage.material = originalMaterial;
        }
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}