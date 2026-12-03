using System;
using System.Collections.Generic;
using UnityEngine;

// Turns the local progress into one JSON for the cloud, and puts a cloud one back.
// Volume and language stay on the device.
public static class CloudSave
{
    // The machine assets have to live in Resources/Machines, like the skins and the languages.
    private const string MachinesFolder = "Machines";

    // The same keys SaveData, Achievements, SkinSave, RunSave and MachineTutorial use. Keep them equal.
    private const string TicketsKey = "tickets";
    private const string MachineUnlockedKey = "unlocked_";
    private const string AchievementKey = "achievement_";
    private const string SkinUnlockedKey = "skin_unlocked_";
    private const string SkinEquippedKey = "skin_equipped";
    private const string RunKey = "run_";
    private const string TutorialKey = "tutorial_";

    [Serializable]
    private struct RunEntry
    {
        public string machineId;
        public string json;
    }

    [Serializable]
    private class Snapshot
    {
        public int tickets;
        public string[] machines = new string[0];
        public string[] achievements = new string[0];
        public string[] skins = new string[0];
        public string equippedSkin = "";
        public string[] tutorials = new string[0];
        public RunEntry[] runs = new RunEntry[0];
    }

    private static bool warnedEmpty;

    public static string Build()
    {
        Snapshot snapshot = new Snapshot();

        // Through SaveData, so a player who never earned anything still uploads the starting tickets.
        snapshot.tickets = SaveData.Tickets;

        List<string> machines = new List<string>();
        List<string> tutorials = new List<string>();
        List<RunEntry> runs = new List<RunEntry>();

        foreach (MachineData machine in Machines())
        {
            string id = machine.Id;
            if (PlayerPrefs.GetInt(MachineUnlockedKey + id, 0) == 1) machines.Add(id);
            if (PlayerPrefs.GetInt(TutorialKey + id, 0) == 1) tutorials.Add(id);

            string run = PlayerPrefs.GetString(RunKey + id, "");
            if (!string.IsNullOrEmpty(run)) runs.Add(new RunEntry { machineId = id, json = run });
        }

        List<string> achievements = new List<string>();
        foreach (AchievementData achievement in AllAchievements())
        {
            if (PlayerPrefs.GetInt(AchievementKey + achievement.Id, 0) == 1) achievements.Add(achievement.Id);
        }

        List<string> skins = new List<string>();
        foreach (SkinData skin in SkinSave.All)
        {
            if (skin == null) continue;
            if (PlayerPrefs.GetInt(SkinUnlockedKey + skin.Id, 0) == 1) skins.Add(skin.Id);
        }

        snapshot.machines = machines.ToArray();
        snapshot.tutorials = tutorials.ToArray();
        snapshot.runs = runs.ToArray();
        snapshot.achievements = achievements.ToArray();
        snapshot.skins = skins.ToArray();
        snapshot.equippedSkin = PlayerPrefs.GetString(SkinEquippedKey, "");

        return JsonUtility.ToJson(snapshot);
    }

    // Replaces the local progress with the snapshot. An empty text means the account has nothing saved.
    // Returns false, touching nothing, if the JSON is broken.
    public static bool Apply(string json)
    {
        Snapshot snapshot = null;

        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                snapshot = JsonUtility.FromJson<Snapshot>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (snapshot == null) return false;
        }

        ClearProgress();

        // With nothing saved the device stays as a new player, starting tickets included.
        if (snapshot != null)
        {
            PlayerPrefs.SetInt(TicketsKey, Mathf.Max(0, snapshot.tickets));

            foreach (string id in snapshot.machines) PlayerPrefs.SetInt(MachineUnlockedKey + id, 1);
            foreach (string id in snapshot.tutorials) PlayerPrefs.SetInt(TutorialKey + id, 1);
            foreach (string id in snapshot.achievements) PlayerPrefs.SetInt(AchievementKey + id, 1);
            foreach (string id in snapshot.skins) PlayerPrefs.SetInt(SkinUnlockedKey + id, 1);
            foreach (RunEntry run in snapshot.runs) PlayerPrefs.SetString(RunKey + run.machineId, run.json);

            if (!string.IsNullOrEmpty(snapshot.equippedSkin))
            {
                PlayerPrefs.SetString(SkinEquippedKey, snapshot.equippedSkin);
            }
        }

        SaveData.SaveNow();
        return true;
    }

    // Used on logout, so the next person on this device starts clean.
    public static void ResetLocal()
    {
        ClearProgress();
        SaveData.SaveNow();
    }

    // Only the progress goes, the volume and the language stay.
    private static void ClearProgress()
    {
        PlayerPrefs.DeleteKey(TicketsKey);
        PlayerPrefs.DeleteKey(SkinEquippedKey);

        foreach (MachineData machine in Machines())
        {
            string id = machine.Id;
            PlayerPrefs.DeleteKey(MachineUnlockedKey + id);
            PlayerPrefs.DeleteKey(TutorialKey + id);
            PlayerPrefs.DeleteKey(RunKey + id);
        }

        foreach (AchievementData achievement in AllAchievements())
        {
            PlayerPrefs.DeleteKey(AchievementKey + achievement.Id);
        }

        foreach (SkinData skin in SkinSave.All)
        {
            if (skin != null) PlayerPrefs.DeleteKey(SkinUnlockedKey + skin.Id);
        }
    }

    private static MachineData[] Machines()
    {
        MachineData[] found = Resources.LoadAll<MachineData>(MachinesFolder);

        if (found.Length == 0 && !warnedEmpty)
        {
            warnedEmpty = true;
            Debug.LogWarning("CloudSave: no machines found in Resources/" + MachinesFolder + ", nothing will sync.");
        }

        return found;
    }

    // The achievements of every machine, without repeats.
    private static List<AchievementData> AllAchievements()
    {
        List<AchievementData> list = new List<AchievementData>();
        HashSet<string> seen = new HashSet<string>();

        foreach (MachineData machine in Machines())
        {
            if (machine.Achievements == null) continue;

            foreach (AchievementData achievement in machine.Achievements)
            {
                if (achievement != null && seen.Add(achievement.Id)) list.Add(achievement);
            }
        }

        return list;
    }
}