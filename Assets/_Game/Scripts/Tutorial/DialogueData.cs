using UnityEngine;

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Dialogue/Dialogue Data")]
public class DialogueData : ScriptableObject
{
    // New values go at the end, so the assets that already exist keep theirs.
    // Place is where the step can show: the main menu, the machine selection, the machine shop, or anywhere.
    public enum Place { Menu, Selector, Machine, Any }

    // Click: the player presses Continue. Timed: it moves on by itself once the text is typed and the hold time passed.
    // The others wait for the player to do the real action:
    // PlayPressed (Menu Play button), MachineBought (the machine assigned in the guide),
    // MachineChosen (Select on the selector) and RunStarted (Play inside the machine).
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
    }

    // Empty is the id of the tutorial, so it keeps the save keys it always had.
    // Any other dialogue that saves progress needs its own id, and never change it after players have saves.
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