using UnityEngine;

[CreateAssetMenu(fileName = "NewSkin", menuName = "Machines/Skin Data")]
public class SkinData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string id = "";
    [SerializeField] private string nameKey = "";

    [Header("Look")]
    [SerializeField] private Texture2D map;

    [Header("Shop")]
    [SerializeField] private bool unlockedByDefault = false;
    [SerializeField] private int price = 100;
    [SerializeField] private int order = 0;

    // Fill it and never change it after players have saves.
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id;
    public string NameKey => nameKey;
    public Texture2D Map => map;
    public bool UnlockedByDefault => unlockedByDefault;
    public int Price => price;
    public int Order => order;

    private void OnValidate()
    {
        price = Mathf.Max(0, price);
    }
}