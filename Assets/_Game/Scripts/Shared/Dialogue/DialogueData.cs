using UnityEngine;

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Dialogue/Dialogue Data")]
public class DialogueData : ScriptableObject
{
    public enum Place { Menu, Selector, Machine, Any }
    public enum Finish { Click, PlayPressed, MachineBought, MachineChosen, RunStarted, Timed }

    [System.Serializable]
    public struct Step
    {
        public Place place;
        public Finish finish;
        public Sprite portrait;
        public string nameKey;
        public string textKey;

        // The id of a DialogueTarget. Empty means the whole screen goes dark.
        public string targetId;

        // The portrait goes to the right and the text to the left. Off keeps the normal layout.
        public bool iconOnRight;

        // Mirrors the portrait, for a character that ends up looking out of the box.
        public bool flipIcon;
    }

    // Empty is the id of the tutorial, so it keeps the save keys it always had.
    [Header("Identity")]
    [SerializeField] private string id = "";

    // Off for dialogues that play every time, like a character talking.
    [SerializeField] private bool saveProgress = true;

    [Header("Timed steps (seconds)")]
    [SerializeField] private float holdTime = 2f;
    [SerializeField] private float fadeOutTime = 1f;

    [Header("Steps")]
    [SerializeField] private Step[] steps;

    public string Id => id;
    public bool SaveProgress => saveProgress;
    public float HoldTime => holdTime;
    public float FadeOutTime => fadeOutTime;
    public int Count => steps != null ? steps.Length : 0;

    private void OnValidate()
    {
        holdTime = Mathf.Max(0f, holdTime);
        fadeOutTime = Mathf.Max(0f, fadeOutTime);
    }

    public Step Get(int index)
    {
        return steps[index];
    }
}