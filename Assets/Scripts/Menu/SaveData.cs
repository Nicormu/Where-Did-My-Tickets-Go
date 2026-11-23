using UnityEngine;

public static class SaveData
{
    private const string TicketsKey = "tickets";
    private const string UnlockedKey = "unlocked_";

    // Fires after every save, so the autosave indicator can show up.
    public static event System.Action Saved;

    public static int Tickets => PlayerPrefs.GetInt(TicketsKey, 0);

    public static bool IsUnlocked(MachineData machine)
    {
        return machine.UnlockedByDefault || PlayerPrefs.GetInt(UnlockedKey + machine.Id, 0) == 1;
    }

    public static void AddTickets(int amount)
    {
        PlayerPrefs.SetInt(TicketsKey, Mathf.Max(0, Tickets + amount));
        Commit();
    }

    // Spends the tickets and unlocks the machine in one save.
    public static bool TryBuy(MachineData machine)
    {
        if (IsUnlocked(machine) || Tickets < machine.Price) return false;

        PlayerPrefs.SetInt(TicketsKey, Tickets - machine.Price);
        PlayerPrefs.SetInt(UnlockedKey + machine.Id, 1);
        Commit();
        return true;
    }

    public static void ClearAll()
    {
        PlayerPrefs.DeleteAll();
        Commit();
    }

    // In WebGL the data only reaches the browser storage when Save is called.
    private static void Commit()
    {
        PlayerPrefs.Save();
        if (Saved != null) Saved();
    }
}