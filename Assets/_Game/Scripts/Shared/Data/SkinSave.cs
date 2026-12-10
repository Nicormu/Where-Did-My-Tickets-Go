using UnityEngine;

public static class SkinSave
{
    private const string ResourcesFolder = "Skins";
    private const string UnlockedKey = "skin_unlocked_";
    private const string EquippedKey = "skin_equipped";

    private static SkinData[] all;

    // Fires only when a skin was really bought with tickets.
    public static event System.Action<SkinData> Bought;

    public static SkinData[] All
    {
        get
        {
            EnsureLoaded();
            return all;
        }
    }

    public static SkinData Equipped
    {
        get
        {
            EnsureLoaded();
            string saved = PlayerPrefs.GetString(EquippedKey, "");
            SkinData fallback = null;
            foreach (SkinData skin in all)
            {
                if (skin == null) continue;
                if (skin.Id == saved && IsUnlocked(skin)) return skin;
                if (fallback == null && skin.UnlockedByDefault) fallback = skin;
            }
            return fallback;
        }
    }

    public static void Register(SkinData[] list)
    {
        if (list == null || list.Length == 0) return;
        all = (SkinData[])list.Clone();
        SortAll();
    }

    public static bool IsUnlocked(SkinData skin)
    {
        return skin != null && (skin.UnlockedByDefault || PlayerPrefs.GetInt(UnlockedKey + skin.Id, 0) == 1);
    }

    public static bool IsEquipped(SkinData skin)
    {
        return skin != null && Equipped == skin;
    }

    public static bool TryBuy(SkinData skin)
    {
        if (skin == null || IsUnlocked(skin) || SaveData.Tickets < skin.Price) return false;
        PlayerPrefs.SetInt(UnlockedKey + skin.Id, 1);
        SaveData.TrySpend(skin.Price);
        Bought?.Invoke(skin);
        return true;
    }

    public static void Equip(SkinData skin)
    {
        if (skin == null || !IsUnlocked(skin)) return;
        PlayerPrefs.SetString(EquippedKey, skin.Id);
        SaveData.SaveNow();
    }

    private static void EnsureLoaded()
    {
        if (all != null && all.Length > 0) return;
        all = Resources.LoadAll<SkinData>(ResourcesFolder);
        SortAll();
    }

    private static void SortAll()
    {
        System.Array.Sort(all, (a, b) =>
        {
            if (a == null) return 1;
            if (b == null) return -1;
            return a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.name, b.name);
        });
    }
}