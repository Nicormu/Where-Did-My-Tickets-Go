using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeStatRow : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private RectTransform segmentsParent;
    [SerializeField] private Image segmentPrefab;

    [Header("Look")]
    [SerializeField] private Color filledColor = Color.white;
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.25f);

    private UpgradeData upgrade;
    private readonly List<Image> segments = new List<Image>();

    // One segment for every level the upgrade can reach.
    public void Setup(UpgradeData data)
    {
        upgrade = data;

        for (int i = 0; i < data.MaxLevel; i++)
        {
            segments.Add(Instantiate(segmentPrefab, segmentsParent));
        }

        Refresh();
    }

    public void Refresh()
    {
        if (upgrade == null) return;

        // The name is set every time, so a language change shows up on the next round.
        if (nameText != null) nameText.text = Localization.Get(upgrade.NameKey);

        int level = RunUpgrades.GetLevel(upgrade);
        for (int i = 0; i < segments.Count; i++)
        {
            segments[i].color = i < level ? filledColor : emptyColor;
        }
    }
}