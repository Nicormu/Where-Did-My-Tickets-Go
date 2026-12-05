using UnityEngine;

// Where the first-time tutorial is. It stays on this browser: CloudSave doesn't know these keys,
// so logging in or out never touches it.
public static class TutorialSave
{
    private const string StepKey = "guide_step";
    private const string DoneKey = "guide_done";

    public static bool Done => PlayerPrefs.GetInt(DoneKey, 0) == 1;
    public static int Step => PlayerPrefs.GetInt(StepKey, 0);

    // Saves right away but without SaveData.Saved, so the autosave icon doesn't show.
    public static void SetStep(int step)
    {
        PlayerPrefs.SetInt(StepKey, step);
        PlayerPrefs.Save();
    }

    public static void Finish()
    {
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.DeleteKey(StepKey);
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(DoneKey);
        PlayerPrefs.DeleteKey(StepKey);
        PlayerPrefs.Save();
    }
}