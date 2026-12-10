using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using TMPro;

public class ProfileView : MonoBehaviour
{
    [Header("Pieces")]
    [SerializeField] private RectTransform list;
    [SerializeField] private MachineProgressRow machineRowPrefab;

    [Header("Texts")]
    [SerializeField] private TMP_Text usernameText;
    [SerializeField] private TMP_Text ticketsText1;
    [SerializeField] private TMP_Text ticketsText2;
    [SerializeField] private TMP_Text joinedText1;
    [SerializeField] private TMP_Text joinedText2;
    [SerializeField] private TMP_Text lastSeenText1;
    [SerializeField] private TMP_Text lastSeenText2;

    [Header("Machines")]
    [SerializeField] private MachineData[] machines;

    // Off for a public profile: whoever opens it calls Show with that player's data.
    [Header("Own profile")]
    [SerializeField] private bool showsOwnProfile = true;

    private readonly List<MachineProgressRow> rows = new List<MachineProgressRow>();
    private bool built;

    private void Start()
    {
        SaveData.Saved += OnDataChanged;
        AccountService.Changed += OnDataChanged;
        Localization.LanguageChanged += OnDataChanged;
    }

    private void OnDestroy()
    {
        SaveData.Saved -= OnDataChanged;
        AccountService.Changed -= OnDataChanged;
        Localization.LanguageChanged -= OnDataChanged;
    }

    private void OnEnable()
    {
        if (showsOwnProfile) ShowOwn();
    }

    public void Show(ProfileData profile)
    {
        if (profile == null) return;

        EnsureBuilt();

        string tickets = profile.Tickets.ToString();
        string joined = FormatDate(profile.JoinedAt);
        string lastSeen = FormatDate(profile.LastSeenAt);

        SetText(usernameText, profile.Username);
        SetText(ticketsText1, tickets);
        SetText(ticketsText2, tickets);
        SetText(joinedText1, joined);
        SetText(joinedText2, joined);
        SetText(lastSeenText1, lastSeen);
        SetText(lastSeenText2, lastSeen);

        foreach (MachineProgressRow row in rows) row.Show(profile);
    }

    private void ShowOwn()
    {
        Show(ProfileData.FromLocal(machines));
    }

    // The data can change while the view is open, like when the cloud save arrives after a login.
    private void OnDataChanged()
    {
        if (!showsOwnProfile || !isActiveAndEnabled) return;

        ShowOwn();
    }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;

        if (machines == null) return;

        foreach (MachineData machine in machines)
        {
            if (machine == null) continue;

            MachineProgressRow row = Instantiate(machineRowPrefab, list);
            row.Setup(machine);
            rows.Add(row);
        }
    }

    private static string FormatDate(long millis)
    {
        if (millis <= 0) return "-";

        return DateTimeOffset.FromUnixTimeMilliseconds(millis).LocalDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null) text.text = value;
    }
}