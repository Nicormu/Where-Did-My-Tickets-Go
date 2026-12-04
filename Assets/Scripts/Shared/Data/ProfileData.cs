using System.Collections.Generic;

// What a profile screen shows. The own profile is built from this device, a public one will come from the cloud.
public class ProfileData
{
    private readonly HashSet<string> unlocked;

    public string Username { get; }
    public int Tickets { get; }

    // Unix milliseconds, 0 when unknown.
    public long JoinedAt { get; }
    public long LastSeenAt { get; }

    public ProfileData(string username, int tickets, long joinedAt, long lastSeenAt, IEnumerable<string> unlockedIds)
    {
        Username = username ?? "";
        Tickets = tickets;
        JoinedAt = joinedAt;
        LastSeenAt = lastSeenAt;
        unlocked = new HashSet<string>(unlockedIds ?? new string[0]);
    }

    public bool IsUnlocked(AchievementData achievement)
    {
        return achievement != null && unlocked.Contains(achievement.Id);
    }

    public static ProfileData FromLocal(MachineData[] machines)
    {
        List<string> ids = new List<string>();

        if (machines != null)
        {
            foreach (MachineData machine in machines)
            {
                if (machine == null || machine.Achievements == null) continue;

                foreach (AchievementData achievement in machine.Achievements)
                {
                    if (achievement != null && Achievements.IsUnlocked(achievement)) ids.Add(achievement.Id);
                }
            }
        }

        return new ProfileData(AccountService.Username, SaveData.Tickets, AccountService.JoinedAt, AccountService.LastSeenAt, ids);
    }
}