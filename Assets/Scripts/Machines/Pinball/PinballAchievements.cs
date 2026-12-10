using System.Collections;
using UnityEngine;

public class PinballAchievements : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballRun run;
    [SerializeField] private PinballGame game;
    [SerializeField] private ComboMeter combo;
    [SerializeField] private MachineSceneController controller;

    [Header("Achievements")]
    [SerializeField] private AchievementData[] achievements;

    // The multiplier grows in steps of 0.1, so this keeps a float rounding from missing it by one hit.
    private const float MultiplierMargin = 0.001f;

    private bool platinumDirty;

    private void OnValidate()
    {
        if (run == null) run = GetComponent<PinballRun>();
        if (game == null) game = GetComponent<PinballGame>();
        if (combo == null) combo = GetComponent<ComboMeter>();
        if (controller == null) controller = GetComponent<MachineSceneController>();
    }

    private void Start()
    {
        game.BallLost += OnBallLost;
        game.BallRestarted += OnBallRestarted;
        game.ScoreChanged += OnRoundScoreChanged;
        run.WalletChanged += OnWalletChanged;
        run.RoundChanged += OnRoundChanged;
        run.RunEnded += OnRunEnded;
        run.UpgradeBought += OnUpgradeBought;
        if (combo != null) combo.Changed += OnComboChanged;

        SkinSave.Bought += OnSkinBought;
        Achievements.Unlocked += OnAchievementUnlocked;

        // Also checked when the scene opens, for saves that come from the cloud.
        platinumDirty = true;
        StartCoroutine(CheckSkinsNextFrame());
    }

    private void OnDestroy()
    {
        if (game != null)
        {
            game.BallLost -= OnBallLost;
            game.BallRestarted -= OnBallRestarted;
            game.ScoreChanged -= OnRoundScoreChanged;
        }

        if (run != null)
        {
            run.WalletChanged -= OnWalletChanged;
            run.RoundChanged -= OnRoundChanged;
            run.RunEnded -= OnRunEnded;
            run.UpgradeBought -= OnUpgradeBought;
        }

        if (combo != null) combo.Changed -= OnComboChanged;

        SkinSave.Bought -= OnSkinBought;
        Achievements.Unlocked -= OnAchievementUnlocked;
    }

    // The Platinum waits for the end of the frame, so it always shows after the achievement that completed it.
    private void LateUpdate()
    {
        if (!platinumDirty) return;

        platinumDirty = false;
        CheckPlatinum();
    }

    private void OnAchievementUnlocked(AchievementData unlocked)
    {
        if (unlocked != null && unlocked.Kind != AchievementData.Trigger.Platinum) platinumDirty = true;
    }

    // Every achievement of the machine except the Platinum itself, and at least one real one.
    private void CheckPlatinum()
    {
        MachineData machine = controller != null ? controller.Machine : null;
        if (machine == null || machine.Achievements == null) return;

        AchievementData platinum = null;
        bool any = false;

        foreach (AchievementData achievement in machine.Achievements)
        {
            if (achievement == null) continue;

            if (achievement.Kind == AchievementData.Trigger.Platinum)
            {
                platinum = achievement;
                continue;
            }

            if (!Achievements.IsUnlocked(achievement)) return;
            any = true;
        }

        if (platinum == null || !any) return;

        Achievements.Unlock(platinum);
    }

    // A ball lost with nothing scored in the round, and no combo waiting to pay.
    private void OnBallLost(int ballsLeft)
    {
        Unlock(AchievementData.Trigger.FirstLoss);

        if (game.Score <= 0 && (combo == null || !combo.IsActive))
        {
            Unlock(AchievementData.Trigger.AreUSerious);
        }

        if (ballsLeft <= 0 && !run.IsTargetReached)
        {
            Unlock(AchievementData.Trigger.FirstRunLoss);
        }
    }

    private void OnBallRestarted()
    {
        Unlock(AchievementData.Trigger.BallRestart);
    }

    private void OnUpgradeBought(UpgradeData bought)
    {
        Unlock(AchievementData.Trigger.FirstUpgrade);

        if (RunUpgrades.IsMaxed(bought)) Unlock(AchievementData.Trigger.MaxedUpgrade);
        if (AllUpgradesMaxed()) Unlock(AchievementData.Trigger.AllUpgrades);
    }

    private bool AllUpgradesMaxed()
    {
        UpgradeData[] all = run.Upgrades;
        if (all == null) return false;

        bool any = false;
        foreach (UpgradeData upgrade in all)
        {
            if (upgrade == null) continue;
            if (!RunUpgrades.IsMaxed(upgrade)) return false;
            any = true;
        }

        return any;
    }

    private void OnSkinBought(SkinData bought)
    {
        CheckSkins();
    }

    // Waits a frame so the toast is already listening when something unlocks on entering the scene.
    private IEnumerator CheckSkinsNextFrame()
    {
        yield return null;
        CheckSkins();
    }

    // Reads what the player really owns, so old saves and cloud saves count too.
    // The skins of this machine's shop are the ones the SkinSelector registered.
    private void CheckSkins()
    {
        SkinData[] skins = SkinSave.All;
        if (skins == null || skins.Length == 0) return;

        bool anyBought = false;
        bool allOwned = true;

        foreach (SkinData skin in skins)
        {
            if (skin == null) continue;

            if (!SkinSave.IsUnlocked(skin))
            {
                allOwned = false;
                continue;
            }

            // The free default skin is unlocked from the start, it doesn't count as a purchase.
            if (!skin.UnlockedByDefault) anyBought = true;
        }

        if (anyBought) Unlock(AchievementData.Trigger.FirstSkinPurchase);
        if (anyBought && allOwned) Unlock(AchievementData.Trigger.AllSkins);
    }

    private void OnRoundScoreChanged(int score)
    {
        Reach(AchievementData.Trigger.RoundScore, score);
    }

    // PinballRun updates its total score right before this event, so the run total is already current here.
    private void OnWalletChanged(int wallet)
    {
        Reach(AchievementData.Trigger.RunScore, run.TotalScore);
    }

    private void OnComboChanged()
    {
        if (combo == null || combo.Hits <= 0) return;

        Reach(AchievementData.Trigger.ComboMultiplier, combo.Multiplier + MultiplierMargin);
    }

    private void OnRoundChanged(int round)
    {
        Reach(AchievementData.Trigger.ReachRound, round);
    }

    private void OnRunEnded(PinballRun.RunResult result)
    {
        if (result.Won)
        {
            Unlock(AchievementData.Trigger.WinRun);
            return;
        }

        // Lost in this round: out of balls before reaching its target.
        if (run.IsTargetReached || achievements == null) return;

        foreach (AchievementData achievement in achievements)
        {
            if (achievement == null || achievement.Kind != AchievementData.Trigger.LoseInRound) continue;
            if (run.Round == Mathf.RoundToInt(achievement.Value)) Achievements.Unlock(achievement);
        }
    }

    // Unlocks every achievement of that trigger whose value is already reached.
    private void Reach(AchievementData.Trigger trigger, float amount)
    {
        if (achievements == null) return;

        foreach (AchievementData achievement in achievements)
        {
            if (achievement == null || achievement.Kind != trigger) continue;
            if (amount >= achievement.Value) Achievements.Unlock(achievement);
        }
    }

    private void Unlock(AchievementData.Trigger trigger)
    {
        if (achievements == null) return;

        foreach (AchievementData achievement in achievements)
        {
            if (achievement != null && achievement.Kind == trigger) Achievements.Unlock(achievement);
        }
    }
}