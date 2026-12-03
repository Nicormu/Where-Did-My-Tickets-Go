using System.Collections.Generic;
using UnityEngine;

// Levels bought during the current run. A new run clears them.
public static class RunUpgrades
{
    // The fall never gets slower than this, so gravity can't reach zero.
    private const float MinGravityFactor = 0.1f;

    private static readonly Dictionary<UpgradeData, int> levels = new Dictionary<UpgradeData, int>();

    // Fires when a level is bought or the run starts over.
    public static event System.Action Changed;

    // The bonuses add up: 0.25 per level at level 2 gives x1.5.
    public static float ScoreMultiplier => 1f + Total(UpgradeData.Effect.ScoreMultiplier);
    public static float BallSpeedMultiplier => 1f + Total(UpgradeData.Effect.BallSpeed);
    public static float GravityMultiplier => Mathf.Max(MinGravityFactor, 1f - Total(UpgradeData.Effect.SlowFall));

    public static int GetLevel(UpgradeData upgrade)
    {
        return levels.TryGetValue(upgrade, out int level) ? level : 0;
    }

    public static bool IsMaxed(UpgradeData upgrade)
    {
        return GetLevel(upgrade) >= upgrade.MaxLevel;
    }

    // The next level costs more the more levels were already bought.
    public static int PriceOf(UpgradeData upgrade)
    {
        float factor = 1f + upgrade.PriceGrowth * GetLevel(upgrade);
        return Mathf.RoundToInt(upgrade.Price * factor);
    }

    public static void Add(UpgradeData upgrade)
    {
        if (upgrade == null || IsMaxed(upgrade)) return;

        levels[upgrade] = GetLevel(upgrade) + 1;
        Changed?.Invoke();
    }

    public static void Reset()
    {
        levels.Clear();
        Changed?.Invoke();
    }

    // Ids and levels of what was bought, to save the run.
    public static void Export(out string[] ids, out int[] amounts)
    {
        ids = new string[levels.Count];
        amounts = new int[levels.Count];

        int i = 0;
        foreach (KeyValuePair<UpgradeData, int> pair in levels)
        {
            ids[i] = pair.Key.Id;
            amounts[i] = pair.Value;
            i++;
        }
    }

    // Puts the levels back from a save, finding each upgrade by its Id.
    public static void Restore(UpgradeData[] all, string[] ids, int[] amounts)
    {
        levels.Clear();

        if (all != null && ids != null && amounts != null)
        {
            int count = Mathf.Min(ids.Length, amounts.Length);
            for (int i = 0; i < count; i++)
            {
                foreach (UpgradeData upgrade in all)
                {
                    if (upgrade == null || upgrade.Id != ids[i]) continue;

                    levels[upgrade] = Mathf.Clamp(amounts[i], 0, upgrade.MaxLevel);
                    break;
                }
            }
        }

        Changed?.Invoke();
    }

    public static float Total(UpgradeData.Effect effect)
    {
        float sum = 0f;
        foreach (KeyValuePair<UpgradeData, int> pair in levels)
        {
            if (pair.Key.Kind == effect) sum += pair.Key.ValuePerLevel * pair.Value;
        }
        return sum;
    }
}