using UnityEngine;

[CreateAssetMenu(fileName = "NewTutorial", menuName = "Tutorial/Tutorial Data")]
public class TutorialData : ScriptableObject
{
    // New values go at the end, so the assets that already exist keep theirs.
    // Place is where the step can show: the main menu, the machine selection or the machine shop.
    public enum Place { Menu, Selector, Machine }

    // Click: the player presses Continue. The others wait for the player to do the real action:
    // PlayPressed (Menu Play button), MachineBought (the machine assigned in the guide),
    // MachineChosen (Select on the selector) and RunStarted (Play inside the machine).
    public enum Finish { Click, PlayPressed, MachineBought, MachineChosen, RunStarted }

    [System.Serializable]
    public struct Step
    {
        public Place place;
        public Finish finish;
        public Sprite portrait;
        public string nameKey;
        public string textKey;

        // The id of a TutorialTarget. Empty means the whole screen goes dark.
        public string targetId;
    }

    [Header("Steps")]
    [SerializeField] private Step[] steps;

    public int Count => steps != null ? steps.Length : 0;

    public Step Get(int index)
    {
        return steps[index];
    }
}