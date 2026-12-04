using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public static class AccountService
{
    public enum Failure { Unavailable, InvalidUsername, WeakPassword, UsernameTaken, WrongCredentials, PopupBlocked, Cancelled, Network, Unknown }

    // What the service is waiting for. A sign in action turns into a cloud step once the account state arrives.
    private enum Step { None, Register, Login, Google, Claim, Download, UploadNew, UploadManual, UploadLogout, Logout }

    public const int MinUsername = 3;
    public const int MaxUsername = 16;
    public const int MaxLoginInput = 128;
    public const int MinPassword = 6;

    private const string ConfigName = "FirebaseConfig";

    [Serializable]
    private class Message
    {
        public string type;
        public bool signedIn;
        public string uid;
        public string username;
        public bool needsUsername;
        public long joinedAt;
        public long lastSeen;
        public string code;
        public bool exists;
        public string data;
    }

    private delegate void MessageCallback(IntPtr message);

    private static readonly MessageCallback callback = OnMessage;

    private static Step step = Step.None;

    public static event Action Changed;
    public static event Action<Failure> Failed;

    // Fires when a manual save to the cloud ends. True if it worked.
    public static event Action<bool> CloudSaved;

    public static bool Available { get; private set; }
    public static bool IsReady { get; private set; }
    public static bool Busy { get; private set; }
    public static bool SignedIn { get; private set; }
    public static bool NeedsUsername { get; private set; }
    public static string Username { get; private set; } = "";
    public static string Uid { get; private set; } = "";

    // Unix milliseconds, 0 while unknown or signed out.
    public static long JoinedAt { get; private set; }
    public static long LastSeenAt { get; private set; }

    private static bool InCloudStep =>
        step == Step.Download || step == Step.UploadNew || step == Step.UploadManual || step == Step.UploadLogout;

    public static void Init()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseConfig config = Resources.Load<FirebaseConfig>(ConfigName);
        if (config == null || !config.IsFilled)
        {
            Debug.LogWarning("AccountService: no filled FirebaseConfig in Resources, accounts are off.");
            return;
        }

        Available = true;
        Bridge.FirebaseInit(config.ToJson(), callback);
#elif UNITY_EDITOR
        Available = true;
        IsReady = true;
        Changed?.Invoke();
#endif
    }

    public static bool IsValidUsername(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Length < MinUsername || name.Length > MaxUsername) return false;

        foreach (char c in name)
        {
            bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
            if (!ok) return false;
        }

        return true;
    }

    public static bool IsValidLoginIdentifier(string input)
    {
        if (string.IsNullOrEmpty(input) || input.Length < MinUsername || input.Length > MaxLoginInput) return false;
        if (input.Contains("@")) return input.Contains(".");
        return IsValidUsername(input);
    }

    public static void Register(string username, string password)
    {
        if (!CanStart() || SignedIn) return;

        if (!IsValidUsername(username)) { Failed?.Invoke(Failure.InvalidUsername); return; }
        if (password == null || password.Length < MinPassword) { Failed?.Invoke(Failure.WeakPassword); return; }

        step = Step.Register;

#if UNITY_EDITOR
        Handle(State(true, EditorUid(username), username, false));
#else
        Begin();
        Bridge.FirebaseRegister(username, password);
#endif
    }

    public static void Login(string usernameOrEmail, string password)
    {
        if (!CanStart() || SignedIn) return;

        if (!IsValidLoginIdentifier(usernameOrEmail)) { Failed?.Invoke(Failure.InvalidUsername); return; }
        if (string.IsNullOrEmpty(password)) { Failed?.Invoke(Failure.WrongCredentials); return; }

        step = Step.Login;

#if UNITY_EDITOR
        string name = usernameOrEmail.Contains("@") ? usernameOrEmail.Split('@')[0] : usernameOrEmail;
        Handle(State(true, EditorUid(name), name, false));
#else
        Begin();
        Bridge.FirebaseLogin(usernameOrEmail, password);
#endif
    }

    public static void SignInWithGoogle()
    {
        if (!CanStart() || SignedIn) return;

        step = Step.Google;

#if UNITY_EDITOR
        Handle(State(true, "editor-google-uid", "", true));
#else
        Begin();
        Bridge.FirebaseGoogle();
#endif
    }

    public static void ClaimUsername(string username)
    {
        if (!CanStart() || !SignedIn || !NeedsUsername) return;

        if (!IsValidUsername(username)) { Failed?.Invoke(Failure.InvalidUsername); return; }

        step = Step.Claim;

#if UNITY_EDITOR
        Handle(State(true, Uid, username, false));
#else
        Begin();
        Bridge.FirebaseClaim(username);
#endif
    }

    public static void Logout()
    {
        if (!CanStart() || !SignedIn) return;

        // The progress goes up first, because logging out wipes it from the device.
        StartCloud(Step.UploadLogout);
    }

    // Uploads the device progress to the account. The result comes through CloudSaved.
    public static bool SaveToCloud()
    {
        if (!CanStart() || !SignedIn || NeedsUsername) return false;

        StartCloud(Step.UploadManual);
        return true;
    }

    private static bool CanStart()
    {
        return Available && IsReady && !Busy;
    }

    private static void Begin()
    {
        Busy = true;
        Changed?.Invoke();
    }

    private static void StartCloud(Step next)
    {
        step = next;
        Begin();

        if (next == Step.Download) Bridge.FirebaseSaveGet();
        else Bridge.FirebaseSaveSet(CloudSave.Build());
    }

    [AOT.MonoPInvokeCallback(typeof(MessageCallback))]
    private static void OnMessage(IntPtr message)
    {
        Handle(Marshal.PtrToStringUTF8(message));
    }

    private static void Handle(string json)
    {
        Message message = JsonUtility.FromJson<Message>(json);
        if (message == null) return;

        switch (message.type)
        {
            case "state": HandleState(message); break;
            case "save": HandleLoaded(message); break;
            case "saved": HandleSaved(); break;
            case "leaderboard": LeaderboardService.OnBoard(json); break;
            case "profile": LeaderboardService.OnProfile(json); break;
            default: HandleError(ParseFailure(message.code)); break;
        }
    }

    private static void HandleState(Message message)
    {
        IsReady = true;
        SignedIn = message.signedIn;
        Uid = message.uid ?? "";
        Username = message.username ?? "";
        NeedsUsername = message.signedIn && message.needsUsername;
        JoinedAt = message.signedIn ? message.joinedAt : 0;
        LastSeenAt = message.signedIn ? message.lastSeen : 0;

        // A repeated state while the cloud is working: that work isn't over yet.
        if (InCloudStep)
        {
            Changed?.Invoke();
            return;
        }

        Busy = false;
        Step current = step;
        bool ready = SignedIn && !NeedsUsername;

        if (ready && (current == Step.Register || current == Step.Claim))
        {
            // New account: what the device has becomes its first save.
            StartCloud(Step.UploadNew);
            return;
        }

        if (ready && (current == Step.Login || current == Step.Google))
        {
            // Existing account: its save replaces whatever the device has.
            StartCloud(Step.Download);
            return;
        }

        if (!SignedIn && current == Step.Logout)
        {
            step = Step.None;
            CloudSave.ResetLocal();
        }
        else if (current == Step.Google && NeedsUsername)
        {
            // New Google account, it waits for the username.
            step = Step.None;
        }

        Changed?.Invoke();
    }

    private static void HandleLoaded(Message message)
    {
        if (step != Step.Download) return;

        step = Step.None;

        string data = message.exists ? message.data : "";
        if (CloudSave.Apply(data))
        {
            Busy = false;
            Changed?.Invoke();
            return;
        }

        AbortSignIn(Failure.Unknown);
    }

    private static void HandleSaved()
    {
        Step done = step;
        if (done != Step.UploadNew && done != Step.UploadManual && done != Step.UploadLogout) return;

        if (done == Step.UploadLogout)
        {
            step = Step.Logout;
            Begin();
            Bridge.FirebaseLogout();
            return;
        }

        step = Step.None;
        Busy = false;

        if (done == Step.UploadManual) CloudSaved?.Invoke(true);
        Changed?.Invoke();
    }

    private static void HandleError(Failure failure)
    {
        Step failed = step;
        step = Step.None;
        Busy = false;

        if (failed == Step.Download)
        {
            AbortSignIn(failure);
            return;
        }

        if (failed == Step.UploadManual) CloudSaved?.Invoke(false);
        else Failed?.Invoke(failure);

        Changed?.Invoke();
    }

    // The account can't give its data, so it signs out instead of leaving the device with a mix.
    private static void AbortSignIn(Failure failure)
    {
        step = Step.None;
        Failed?.Invoke(failure);
        Begin();
        Bridge.FirebaseLogout();
    }

    private static Failure ParseFailure(string code)
    {
        switch (code)
        {
            case "username-taken": return Failure.UsernameTaken;
            case "wrong-credentials": return Failure.WrongCredentials;
            case "weak-password": return Failure.WeakPassword;
            case "popup-blocked": return Failure.PopupBlocked;
            case "cancelled": return Failure.Cancelled;
            case "network": return Failure.Network;
            default: return Failure.Unknown;
        }
    }

#if UNITY_EDITOR
    // In the Editor every username gets its own fake account and its own fake cloud.
    private static readonly Dictionary<string, string> editorCloud = new Dictionary<string, string>();

    private static string EditorUid(string username)
    {
        return "editor-" + username.ToLowerInvariant();
    }

    private static string State(bool signedIn, string uid, string username, bool needsUsername)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        return JsonUtility.ToJson(new Message
        {
            type = "state",
            signedIn = signedIn,
            uid = uid,
            username = username,
            needsUsername = needsUsername,
            joinedAt = signedIn ? now : 0,
            lastSeen = signedIn ? now : 0
        });
    }
#endif

    private static class Bridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] public static extern void FirebaseInit(string configJson, MessageCallback onMessage);
        [DllImport("__Internal")] public static extern void FirebaseRegister(string username, string password);
        [DllImport("__Internal")] public static extern void FirebaseLogin(string username, string password);
        [DllImport("__Internal")] public static extern void FirebaseGoogle();
        [DllImport("__Internal")] public static extern void FirebaseClaim(string username);
        [DllImport("__Internal")] public static extern void FirebaseLogout();
        [DllImport("__Internal")] public static extern void FirebaseSaveGet();
        [DllImport("__Internal")] public static extern void FirebaseSaveSet(string json);
#elif UNITY_EDITOR
        public static void FirebaseInit(string configJson, MessageCallback onMessage) { }
        public static void FirebaseRegister(string username, string password) { }
        public static void FirebaseLogin(string username, string password) { }
        public static void FirebaseGoogle() { }
        public static void FirebaseClaim(string username) { }

        public static void FirebaseLogout()
        {
            Handle(State(false, "", "", false));
        }

        public static void FirebaseSaveGet()
        {
            bool has = editorCloud.TryGetValue(Uid, out string data);
            Handle(JsonUtility.ToJson(new Message { type = "save", exists = has, data = data ?? "" }));
        }

        public static void FirebaseSaveSet(string json)
        {
            editorCloud[Uid] = json;
            Handle(JsonUtility.ToJson(new Message { type = "saved" }));
        }
#else
        public static void FirebaseInit(string configJson, MessageCallback onMessage) { }
        public static void FirebaseRegister(string username, string password) { }
        public static void FirebaseLogin(string username, string password) { }
        public static void FirebaseGoogle() { }
        public static void FirebaseClaim(string username) { }
        public static void FirebaseLogout() { }
        public static void FirebaseSaveGet() { }
        public static void FirebaseSaveSet(string json) { }
#endif
    }
}