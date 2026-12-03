using UnityEngine;

// The run saved from the between-rounds shop, one for each machine.
public static class RunSave
{
    private const string RunKey = "run_";

    [System.Serializable]
    public struct Data
    {
        public int RoundIndex;
        public int Wallet;
        public int BonusTickets;
        public int TotalScore;
        public int TicketsEarned;
        public int BallsLeft;
        public string[] UpgradeIds;
        public int[] UpgradeLevels;

        // What the shop was offering. An empty id is a slot already bought.
        public string[] OfferIds;
        public int RerollCount;
    }

    public static bool Has(string machineId)
    {
        return !string.IsNullOrEmpty(PlayerPrefs.GetString(RunKey + machineId, ""));
    }

    public static void Save(string machineId, Data data)
    {
        PlayerPrefs.SetString(RunKey + machineId, JsonUtility.ToJson(data));
        SaveData.SaveNow();
    }

    public static bool TryLoad(string machineId, out Data data)
    {
        data = default;

        string json = PlayerPrefs.GetString(RunKey + machineId, "");
        if (string.IsNullOrEmpty(json)) return false;

        try
        {
            data = JsonUtility.FromJson<Data>(json);
        }
        catch (System.ArgumentException)
        {
            return false;
        }

        return true;
    }

    // Saves right away but without SaveData.Saved, so the autosave icon doesn't show.
    public static void Clear(string machineId)
    {
        if (!PlayerPrefs.HasKey(RunKey + machineId)) return;

        PlayerPrefs.DeleteKey(RunKey + machineId);
        PlayerPrefs.Save();
    }
}