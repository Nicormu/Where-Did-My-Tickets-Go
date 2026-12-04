using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public static class LeaderboardService
{
    public enum Period { Daily, Weekly, AllTime }

    public const int TopCount = 10;

    [Serializable]
    public struct Entry
    {
        public string uid;
        public string username;
        public int earned;
    }

    [Serializable]
    private class BoardMessage
    {
        public string type;
        public string period;
        public bool failed;
        public Entry[] entries;
    }

    [Serializable]
    private class ProfileMessage
    {
        public string type;
        public string uid;
        public bool failed;
        public bool exists;
        public string username;
        public int tickets;
        public long joinedAt;
        public long lastSeen;
        public string[] achievements;
    }

    // Period, the top entries, and false if the board couldn't be read.
    public static event Action<Period, Entry[], bool> BoardLoaded;

    // The uid asked for and its profile, null if it couldn't be read.
    public static event Action<string, ProfileData> ProfileLoaded;

    private static Period requestedPeriod;
    private static bool boardPending;
    private static string requestedUid = "";
    private static bool profilePending;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        boardPending = false;
        profilePending = false;
        requestedUid = "";
#if UNITY_EDITOR
        editorEarned = 0;
#endif
    }

    // Called when the player earns tickets. Without an account nothing is counted.
    public static void ReportEarned(int amount)
    {
        if (amount <= 0 || !AccountService.SignedIn || AccountService.NeedsUsername) return;

#if UNITY_EDITOR
        editorEarned += amount;
#endif
        Bridge.FirebaseLeaderboardAdd(AccountService.Username, amount);
    }

    public static void LoadBoard(Period period)
    {
        requestedPeriod = period;
        boardPending = true;

#if UNITY_EDITOR
        FinishBoard(EditorBoard(period), true);
#else
        if (!AccountService.Available || !AccountService.IsReady)
        {
            FinishBoard(null, false);
            return;
        }

        Bridge.FirebaseLeaderboardGet(PeriodName(period));
#endif
    }

    public static void LoadProfile(string uid)
    {
        requestedUid = uid ?? "";
        profilePending = true;

#if UNITY_EDITOR
        FinishProfile(EditorProfile(requestedUid));
#else
        if (string.IsNullOrEmpty(requestedUid) || !AccountService.Available || !AccountService.IsReady)
        {
            FinishProfile(null);
            return;
        }

        Bridge.FirebaseProfileGet(requestedUid);
#endif
    }

    // AccountService calls this when the browser answers.
    public static void OnBoard(string json)
    {
        BoardMessage message = JsonUtility.FromJson<BoardMessage>(json);
        if (message == null || message.period != PeriodName(requestedPeriod)) return;

        FinishBoard(message.entries, !message.failed);
    }

    public static void OnProfile(string json)
    {
        ProfileMessage message = JsonUtility.FromJson<ProfileMessage>(json);
        if (message == null || message.uid != requestedUid) return;

        if (message.failed || !message.exists)
        {
            FinishProfile(null);
            return;
        }

        FinishProfile(new ProfileData(message.username, message.tickets, message.joinedAt, message.lastSeen, message.achievements));
    }

    private static void FinishBoard(Entry[] entries, bool ok)
    {
        if (!boardPending) return;

        boardPending = false;
        BoardLoaded?.Invoke(requestedPeriod, entries ?? new Entry[0], ok);
    }

    private static void FinishProfile(ProfileData profile)
    {
        if (!profilePending) return;

        profilePending = false;
        ProfileLoaded?.Invoke(requestedUid, profile);
    }

    private static string PeriodName(Period period)
    {
        switch (period)
        {
            case Period.Daily: return "daily";
            case Period.Weekly: return "weekly";
            default: return "alltime";
        }
    }

#if UNITY_EDITOR
    // In the Editor the boards are fake. Your own entry shows up once you earn tickets while signed in.
    private static int editorEarned;

    private static readonly string[] fakeNames =
    {
        "PixelKid", "NeonFox", "CoinHunter", "ArcadeAce", "BallWizard", "TicketBoss",
        "Flipster", "LuckyLou", "RetroRay", "BumperBen", "SpinDoc", "ComboKing"
    };

    private static Entry[] EditorBoard(Period period)
    {
        int scale = period == Period.AllTime ? 10 : (period == Period.Weekly ? 3 : 1);
        List<Entry> list = new List<Entry>();

        for (int i = 0; i < fakeNames.Length; i++)
        {
            list.Add(new Entry
            {
                uid = "editor-" + fakeNames[i].ToLowerInvariant(),
                username = fakeNames[i],
                earned = (fakeNames.Length - i) * 100 * scale
            });
        }

        if (editorEarned > 0 && AccountService.SignedIn)
        {
            list.Add(new Entry { uid = AccountService.Uid, username = AccountService.Username, earned = editorEarned });
        }

        list.Sort((a, b) => b.earned.CompareTo(a.earned));
        if (list.Count > TopCount) list.RemoveRange(TopCount, list.Count - TopCount);

        return list.ToArray();
    }

    private static ProfileData EditorProfile(string uid)
    {
        string name = uid.StartsWith("editor-") ? uid.Substring(7) : uid;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        return new ProfileData(name, 250, now, now, new string[0]);
    }
#endif

    private static class Bridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] public static extern void FirebaseLeaderboardAdd(string username, int amount);
        [DllImport("__Internal")] public static extern void FirebaseLeaderboardGet(string period);
        [DllImport("__Internal")] public static extern void FirebaseProfileGet(string uid);
#else
        public static void FirebaseLeaderboardAdd(string username, int amount) { }
        public static void FirebaseLeaderboardGet(string period) { }
        public static void FirebaseProfileGet(string uid) { }
#endif
    }
}