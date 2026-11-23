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
    [SerializeField] private int frontFrame = 0;

    [Header("Unlock")]
    [SerializeField] private bool unlockedByDefault = false;
    [SerializeField] private int price = 100;

    // Falls back to the asset name, so fill the Id and never change it after players have saves.
    public string Id => string.IsNullOrWhiteSpace(id) ? name : id;
    public string DisplayName => displayName;
    public string SceneName => sceneName;
    public Sprite[] Frames => frames;
    public int FrontFrame => frontFrame;
    public bool UnlockedByDefault => unlockedByDefault;
    public int Price => price;

    private void OnValidate()
    {
        price = Mathf.Max(0, price);
        int last = frames != null ? Mathf.Max(0, frames.Length - 1) : 0;
        frontFrame = Mathf.Clamp(frontFrame, 0, last);
    }
}