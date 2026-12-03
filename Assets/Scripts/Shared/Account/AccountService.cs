using System;
using System.Runtime.InteropServices;
using UnityEngine;

public static class AccountService
{
    public enum Failure { Unavailable, InvalidUsername, WeakPassword, UsernameTaken, WrongCredentials, PopupBlocked, Cancelled, Network, Unknown }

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
        public string code;
    }

    private delegate void MessageCallback(IntPtr message);

    private static readonly MessageCallback callback = OnMessage;

    public static event Action Changed;
    public static event Action<Failure> Failed;

    public static bool Available { get; private set; }
    public static bool IsReady { get; private set; }
    public static bool Busy { get; private set; }
    public static bool SignedIn { get; private set; }
    public static bool NeedsUsername { get; private set; }
    public static string Username { get; private set; } = "";
    public static string Uid { get; private set; } = "";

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

#if UNITY_EDITOR
        SignedIn = true;
        NeedsUsername = false;
        Username = username;
        Uid = "editor-uid";
        Changed?.Invoke();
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

#if UNITY_EDITOR
        SignedIn = true;
        NeedsUsername = false;
        Username = usernameOrEmail.Contains("@") ? usernameOrEmail.Split('@')[0] : usernameOrEmail;
        Uid = "editor-uid";
        Changed?.Invoke();
#else
        Begin();
        Bridge.FirebaseLogin(usernameOrEmail, password);
#endif
    }

    public static void SignInWithGoogle()
    {
        if (!CanStart() || SignedIn) return;

#if UNITY_EDITOR
        SignedIn = true;
        NeedsUsername = true;
        Username = "";
        Uid = "editor-google-uid";
        Changed?.Invoke();
#else
        Begin();
        Bridge.FirebaseGoogle();
#endif
    }

    public static void ClaimUsername(string username)
    {
        if (!CanStart() || !SignedIn || !NeedsUsername) return;

        if (!IsValidUsername(username)) { Failed?.Invoke(Failure.InvalidUsername); return; }

#if UNITY_EDITOR
        NeedsUsername = false;
        Username = username;
        Changed?.Invoke();
#else
        Begin();
        Bridge.FirebaseClaim(username);
#endif
    }

    public static void Logout()
    {
        if (!CanStart() || !SignedIn) return;

#if UNITY_EDITOR
        SignedIn = false;
        NeedsUsername = false;
        Username = "";
        Uid = "";
        Changed?.Invoke();
#else
        Begin();
        Bridge.FirebaseLogout();
#endif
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

    [AOT.MonoPInvokeCallback(typeof(MessageCallback))]
    private static void OnMessage(IntPtr message)
    {
        Handle(Marshal.PtrToStringUTF8(message));
    }

    private static void Handle(string json)
    {
        Message message = JsonUtility.FromJson<Message>(json);
        if (message == null) return;

        Busy = false;

        if (message.type == "state")
        {
            IsReady = true;
            SignedIn = message.signedIn;
            Uid = message.uid ?? "";
            Username = message.username ?? "";
            NeedsUsername = message.signedIn && message.needsUsername;
            Changed?.Invoke();
            return;
        }

        Failed?.Invoke(ParseFailure(message.code));
        Changed?.Invoke();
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

    private static class Bridge
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] public static extern void FirebaseInit(string configJson, MessageCallback onMessage);
        [DllImport("__Internal")] public static extern void FirebaseRegister(string username, string password);
        [DllImport("__Internal")] public static extern void FirebaseLogin(string username, string password);
        [DllImport("__Internal")] public static extern void FirebaseGoogle();
        [DllImport("__Internal")] public static extern void FirebaseClaim(string username);
        [DllImport("__Internal")] public static extern void FirebaseLogout();
#else
        public static void FirebaseInit(string configJson, MessageCallback onMessage) { }
        public static void FirebaseRegister(string username, string password) { }
        public static void FirebaseLogin(string username, string password) { }
        public static void FirebaseGoogle() { }
        public static void FirebaseClaim(string username) { }
        public static void FirebaseLogout() { }
#endif
    }
}