using UnityEngine;

public static class DialogueSave
{
    private const string StepKeyBase = "guide_step";
    private const string DoneKeyBase = "guide_done";

    private static string userPrefix = "";

    // An empty id gives the same keys the tutorial always used.
    private static string Key(string baseKey, string id)
    {
        string key = string.IsNullOrEmpty(id) ? baseKey : baseKey + "_" + id;
        return string.IsNullOrEmpty(userPrefix) ? key : userPrefix + "_" + key;
    }

    public static bool IsDone(string id)
    {
        return PlayerPrefs.GetInt(Key(DoneKeyBase, id), 0) == 1;
    }

    public static int GetStep(string id)
    {
        return PlayerPrefs.GetInt(Key(StepKeyBase, id), 0);
    }

    public static void SetUser(string userId)
    {
        userPrefix = userId ?? "";
    }

    public static void SetStep(string id, int step)
    {
        PlayerPrefs.SetInt(Key(StepKeyBase, id), step);
        PlayerPrefs.Save();
    }

    public static void Finish(string id)
    {
        PlayerPrefs.SetInt(Key(DoneKeyBase, id), 1);
        PlayerPrefs.DeleteKey(Key(StepKeyBase, id));
        PlayerPrefs.Save();
    }

    public static void Reset(string id)
    {
        PlayerPrefs.DeleteKey(Key(DoneKeyBase, id));
        PlayerPrefs.DeleteKey(Key(StepKeyBase, id));
        PlayerPrefs.Save();
    }
}