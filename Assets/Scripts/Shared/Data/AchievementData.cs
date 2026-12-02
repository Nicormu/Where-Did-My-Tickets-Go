using UnityEngine;

[CreateAssetMenu(fileName = "NewAchievement", menuName = "Machines/Achievement Data")]
public class AchievementData : ScriptableObject
{
    // New triggers go at the end, so the assets that already exist keep their value.
    // FirstLoss, WinRun, FirstUpgrade, AllUpgrades, MaxedUpgrade and BallRestart ignore the value.
    // ComboMultiplier: the multiplier (2, 3, 4). RoundScore and RunScore: the points.
    // ReachRound and LoseInRound: the round number.
    public enum Trigger { FirstLoss, ComboMultiplier, RoundScore, RunScore, WinRun, ReachRound, LoseInRound, AreUSerious, FirstRunLoss,FirstUpgrade, AllUpgrades, MaxedUpgrade, BallRestart }

    [Header("Identity")]
    [SerializeField] private string id = "";
    [SerializeField] private string nameKey = "";
    [SerializeField] private string descriptionKey = "";

    [Header("Look")]
    [SerializeField] private Sprite icon;
    [SerializeField] private bool secret = false;

    [Header("Unlock")]
    [SerializeField] private Trigger trigger = Trigger.FirstLoss;
    [SerializeField] private float value = 1f;

    // Fill it and never change it after players have saves.
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id;
    public string NameKey => nameKey;
    public string DescriptionKey => descriptionKey;
    public Sprite Icon => icon;
    public bool IsSecret => secret;
    public Trigger Kind => trigger;
    public float Value => value;

    private void OnValidate()
    {
        value = Mathf.Max(0f, value);
    }
}