using UnityEngine;

public static class TutorialSave
{
    private const string StepKeyBase = "guide_step";
    private const string DoneKeyBase = "guide_done";

    private static string userPrefix = "";

    private static string StepKey => string.IsNullOrEmpty(userPrefix) ? StepKeyBase : userPrefix + "_" + StepKeyBase;
    private static string DoneKey => string.IsNullOrEmpty(userPrefix) ? DoneKeyBase : userPrefix + "_" + DoneKeyBase;

    public static bool Done => PlayerPrefs.GetInt(DoneKey, 0) == 1;
    public static int Step => PlayerPrefs.GetInt(StepKey, 0);

    public static void SetUser(string userId)
    {
        userPrefix = userId ?? "";
    }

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