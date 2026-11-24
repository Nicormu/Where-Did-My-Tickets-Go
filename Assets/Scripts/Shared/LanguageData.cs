using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewLanguage", menuName = "Localization/Language Data")]
public class LanguageData : ScriptableObject
{
    [System.Serializable]
    private struct Entry
    {
        public string key;
        public string text;
    }

    [Header("Identity")]
    [SerializeField] private string code = "en";
    [SerializeField] private string displayName = "English";

    [Header("Texts")]
    [SerializeField] private Entry[] entries;

    private Dictionary<string, string> lookup;

    // The code is what gets saved, so fill it and never change it after players have saves.
    public string Code => code;
    public string DisplayName => displayName;

    private void OnValidate()
    {
        code = string.IsNullOrEmpty(code) ? "" : code.Trim().ToLowerInvariant();
        lookup = null;
    }

    public bool TryGet(string key, out string text)
    {
        if (lookup == null) BuildLookup();
        return lookup.TryGetValue(key, out text);
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<string, string>();
        if (entries == null) return;

        foreach (Entry entry in entries)
        {
            if (string.IsNullOrWhiteSpace(entry.key)) continue;

            if (lookup.ContainsKey(entry.key))
            {
                Debug.LogWarning("LanguageData " + name + ": repeated key " + entry.key);
                continue;
            }

            lookup.Add(entry.key, entry.text);
        }
    }
}