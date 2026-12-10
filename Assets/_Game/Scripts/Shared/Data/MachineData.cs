using UnityEngine;

[CreateAssetMenu(fileName = "NewMachine", menuName = "Machines/Machine Data")]
public class MachineData : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string id = "";
    [SerializeField] private string displayName = "Machine";
    [SerializeField] private string sceneName = "";

    [Header("Look")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private Sprite frontFrame = null;

    [Header("Unlock")]
    [SerializeField] private bool unlockedByDefault = false;
    [SerializeField] private int price = 100;

    [Header("Achievements")]
    [SerializeField] private AchievementData[] achievements;

    public string Id => string.IsNullOrWhiteSpace(id) ? name : id;
    public string DisplayName => displayName;
    public string SceneName => sceneName;
    public Sprite[] Frames => frames;
    public Sprite FrontFrame => frontFrame;
    public bool UnlockedByDefault => unlockedByDefault;
    public int Price => price;
    public AchievementData[] Achievements => achievements;

    private void OnValidate()
    {
        price = Mathf.Max(0, price);
    }
}