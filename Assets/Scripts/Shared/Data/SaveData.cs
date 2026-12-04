using UnityEngine;

public static class SaveData
{
    private const string TicketsKey = "tickets";
    private const string UnlockedKey = "unlocked_";

    // What a player has before earning anything.
    private const int StartingTickets = 50;

    public static event System.Action Saved;

    public static int Tickets => PlayerPrefs.GetInt(TicketsKey, StartingTickets);

    public static bool IsUnlocked(MachineData machine)
    {
        return machine.UnlockedByDefault || PlayerPrefs.GetInt(UnlockedKey + machine.Id, 0) == 1;
    }

    public static void AddTickets(int amount)
    {
        PlayerPrefs.SetInt(TicketsKey, Mathf.Max(0, Tickets + amount));
        Commit();

        // The leaderboard counts what is earned, not the balance.
        LeaderboardService.ReportEarned(amount);
    }

    public static bool TryBuy(MachineData machine)
    {
        if (IsUnlocked(machine) || Tickets < machine.Price) return false;

        PlayerPrefs.SetInt(TicketsKey, Tickets - machine.Price);
        PlayerPrefs.SetInt(UnlockedKey + machine.Id, 1);
        Commit();
        return true;
    }

    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Tickets < amount) return false;

        PlayerPrefs.SetInt(TicketsKey, Tickets - amount);
        Commit();
        return true;
    }

    public static void SaveNow()
    {
        Commit();
        Localization.Reload();
    }

    public static void ClearAll()
    {
        PlayerPrefs.DeleteAll();
        Commit();
    }

    private static void Commit()
    {
        PlayerPrefs.Save();
        if (Saved != null) Saved();
    }
}