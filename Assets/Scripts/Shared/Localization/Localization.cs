using System.Collections.Generic;
using UnityEngine;

public static class Localization
{
    // Language assets live in Assets/Resources/Languages.
    private const string ResourcesFolder = "Languages";

    // Fires after the language changes, so every LocalizedText can refresh.
    public static event System.Action LanguageChanged;

    // All the files that share one code are a single language.
    private class Group
    {
        public string Code;
        public readonly List<LanguageData> Files = new List<LanguageData>();
    }

    private static List<Group> languages;
    private static Group current;
    private static readonly HashSet<string> warnedKeys = new HashSet<string>();

    public static string CurrentName
    {
        get
        {
            EnsureLoaded();
            return current != null && current.Files.Count > 0 ? current.Files[0].DisplayName : "";
        }
    }

    // A missing key shows itself, so it is easy to spot on screen.
    public static string Get(string key)
    {
        EnsureLoaded();
        if (current == null) return key;

        string found = null;

        foreach (LanguageData file in current.Files)
        {
            if (!file.TryGet(key, out string text)) continue;

            if (found == null)
            {
                found = text;
                continue;
            }

            // The first file by name wins, the others are only reported.
            if (warnedKeys.Add(current.Code + "/" + key))
            {
                Debug.LogWarning("Localization: key " + key + " is repeated in " + current.Code + " files, using the first one.");
            }
            break;
        }

        return found ?? key;
    }

    public static void Next()
    {
        EnsureLoaded();
        if (languages.Count < 2) return;

        int index = languages.IndexOf(current);
        Set(languages[(index + 1) % languages.Count]);
    }

    // Forgets the loaded language, so the next read starts again from what is saved.
    // Used after the data reset, since this class survives scene changes.
    public static void Reload()
    {
        languages = null;
        current = null;
        warnedKeys.Clear();
    }

    private static void Set(Group language)
    {
        current = language;
        SettingsData.SetLanguageCode(language.Code);
        if (LanguageChanged != null) LanguageChanged();
    }

    private static void EnsureLoaded()
    {
        if (languages != null) return;

        languages = new List<Group>();

        LanguageData[] files = Resources.LoadAll<LanguageData>(ResourcesFolder);
        if (files.Length == 0)
        {
            Debug.LogWarning("Localization: no languages found in Resources/" + ResourcesFolder + ".");
            return;
        }

        // Sorted by asset name, so inside a language the order is always the same.
        System.Array.Sort(files, (a, b) => string.CompareOrdinal(a.name, b.name));

        foreach (LanguageData file in files)
        {
            Group group = languages.Find(g => g.Code == file.Code);
            if (group == null)
            {
                group = new Group { Code = file.Code };
                languages.Add(group);
            }

            group.Files.Add(file);
        }

        languages.Sort((a, b) => string.CompareOrdinal(a.Code, b.Code));

        string saved = SettingsData.LanguageCode;
        current = languages[0];

        foreach (Group language in languages)
        {
            if (language.Code == saved) current = language;
        }
    }
}