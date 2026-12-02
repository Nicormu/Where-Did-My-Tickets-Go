using UnityEngine;

public class PinballAchievements : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private PinballRun run;
    [SerializeField] private PinballGame game;
    [SerializeField] private ComboMeter combo;

    [Header("Achievements")]
    [SerializeField] private AchievementData[] achievements;

    // The multiplier grows in steps of 0.1, so this keeps a float rounding from missing it by one hit.
    private const float MultiplierMargin = 0.001f;

    private void OnValidate()
    {
        if (run == null) run = GetComponent<PinballRun>();
        if (game == null) game = GetComponent<PinballGame>();
        if (combo == null) combo = GetComponent<ComboMeter>();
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