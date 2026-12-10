using UnityEngine;

[CreateAssetMenu(fileName = "NewAchievement", menuName = "Machines/Achievement Data")]
public class AchievementData : ScriptableObject
{
    // Platinum unlocks by itself when every other achievement of the machine is unlocked.
    public enum Trigger { FirstLoss, ComboMultiplier, RoundScore, RunScore, WinRun, ReachRound, LoseInRound, AreUSerious, FirstRunLoss,FirstUpgrade, AllUpgrades, MaxedUpgrade, BallRestart, FirstSkinPurchase, AllSkins, Platinum }

    [Header("Identity")]
    [SerializeField] private string id = "";
    [SerializeField] private string nameKey = "";
    [SerializeField] private string descriptionKey = "";

    [Header("Look")]
    [SerializeField] private Sprite icon;
    [SerializeField] private bool secret = false;
    [SerializeField] private bool special = false;

    [Header("Unlock")]
    [SerializeField] private Trigger trigger = Trigger.FirstLoss;
    [SerializeField] private float value = 1f;

    // Fill it and never change it after players have saves.
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id;
    public string NameKey => nameKey;
    public string DescriptionKey => descriptionKey;
    public Sprite Icon => icon;
    public bool IsSecret => secret;

    // Special ones shine in the list, locked or not. The Platinum is always special.
    public bool IsSpecial => special || trigger == Trigger.Platinum;
    public Trigger Kind => trigger;
    public float Value => value;

    private void OnValidate()
    {
        value = Mathf.Max(0f, value);
    }
}