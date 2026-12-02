using System.Collections.Generic;
using UnityEngine;

public class UpgradeStats : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballRun run;
    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform list;
    [SerializeField] private UpgradeStatRow rowPrefab;

    [Header("Upgrades")]
    [SerializeField] private UpgradeData[] upgrades;

    private readonly List<UpgradeStatRow> rows = new List<UpgradeStatRow>();

    private void Start()
    {
        panel.SetActive(false);
        BuildRows();

        RunUpgrades.Changed += Refresh;
        run.ShopOpened += OnShopOpened;
        run.RoundBegan += OnRoundBegan;
        run.RunLeft += OnRunLeft;
    }

    private void OnDestroy()
    {
        RunUpgrades.Changed -= Refresh;

        if (run != null)
        {
            run.ShopOpened -= OnShopOpened;
            run.RoundBegan -= OnRoundBegan;
            run.RunLeft -= OnRunLeft;
        }
    }

    private void BuildRows()
    {
        if (upgrades == null) return;

        foreach (UpgradeData upgrade in upgrades)
        {
            if (upgrade == null) continue;

            UpgradeStatRow row = Instantiate(rowPrefab, list);
            row.Setup(upgrade);
            rows.Add(row);
        }
    }

    private void Refresh()
    {
        foreach (UpgradeStatRow row in rows) row.Refresh();
    }

    // It only shows while the shop is open, and the next round hides it.
    private void OnShopOpened()
    {
        Refresh();
        panel.SetActive(true);
    }

    private void OnRoundBegan()
    {
        panel.SetActive(false);
    }

    // Leaving the shop for the machine menu also hides it.
    private void OnRunLeft()
    {
        panel.SetActive(false);
    }
}