using UnityEngine;

public static class Localization
{
    // Language assets live in Assets/Resources/Languages.
    private const string ResourcesFolder = "Languages";

    // Fires after the language changes, so every LocalizedText can refresh.
    public static event System.Action LanguageChanged;

    private static LanguageData[] languages;
    private static LanguageData current;

    public static string CurrentName
    {
        get
        {
            EnsureLoaded();
            return current != null ? current.DisplayName : "";
        }
    }

    // A missing key shows itself, so it is easy to spot on screen.
    public static string Get(string key)
    {
        EnsureLoaded();

        if (current != null && current.TryGet(key, out string text)) return text;
        return key;
    }

    public static void Next()
    {
        EnsureLoaded();
        if (languages.Length < 2) return;

        int index = System.Array.IndexOf(languages, current);
        Set(languages[(index + 1) % languages.Length]);
    }

    // Forgets the loaded language, so the next read starts again from what is saved.
    // Used after the data reset, since this class survives scene changes.
    public static void Reload()
    {
        languages = null;
        current = null;
    }

    private static void Set(LanguageData language)
    {
        current = language;
        SettingsData.SetLanguageCode(language.Code);
        if (LanguageChanged != null) LanguageChanged();
    }

    private static void EnsureLoaded()
    {
        if (languages != null) return;

        languages = Resources.LoadAll<LanguageData>(ResourcesFolder);
        System.Array.Sort(languages, (a, b) => string.CompareOrdinal(a.Code, b.Code));

        if (languages.Length == 0)
        {
            Debug.LogWarning("Localization: no languages found in Resources/" + ResourcesFolder + ".");
            return;
        }

        string saved = SettingsData.LanguageCode;
        current = languages[0];

        foreach (LanguageData language in languages)
        {
            if (language.Code == saved) current = language;
        }
    }
}