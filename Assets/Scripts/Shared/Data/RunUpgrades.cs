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