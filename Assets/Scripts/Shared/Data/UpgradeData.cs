using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgrade", menuName = "Machines/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    // New effects go at the end, so the assets that already exist keep their value.
    public enum Effect { ExtraBalls, ScoreMultiplier, BallSpeed, SlowFall, ComboMax }

    [Header("Identity")]
    [SerializeField] private string id = "";
    [SerializeField] private string nameKey = "";
    [SerializeField] private string descriptionKey = "";

    [Header("Shop")]
    [SerializeField] private int price = 100;
    [SerializeField] private int maxLevel = 1;

    // Each level bought adds this share of the base price: 0.5 makes level 1 cost x1.5. At 0 the price never changes.
    [SerializeField] private float priceGrowth = 0f;

    [Header("Effect")]
    [SerializeField] private Effect effect = Effect.ExtraBalls;
    [SerializeField] private float valuePerLevel = 1f;

    // Fill it and never change it after players have saves.
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id;
    public string NameKey => nameKey;
    public string DescriptionKey => descriptionKey;
    public int Price => price;
    public float PriceGrowth => priceGrowth;
    public int MaxLevel => maxLevel;
    public Effect Kind => effect;
    public float ValuePerLevel => valuePerLevel;

    private void OnValidate()
    {
        price = Mathf.Max(0, price);
        priceGrowth = Mathf.Max(0f, priceGrowth);
        maxLevel = Mathf.Max(1, maxLevel);
    }
}