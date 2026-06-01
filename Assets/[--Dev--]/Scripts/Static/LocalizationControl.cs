using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.Localization.Settings;

public class LocalizationControl : MonoBehaviour
{
    private static string GetLocalizedStringIgnoreCase(string tableName, string key)
    {
        StringTable table = LocalizationSettings.StringDatabase.GetTable(tableName);

        if (table == null)
        {
           Debug.Log($"Localization table not found: {tableName}");
            return key;
        }

        foreach (StringTableEntry entry in table.Values)
        {
            if (entry.Key.Equals(key, System.StringComparison.OrdinalIgnoreCase))
            {
                string value = entry.GetLocalizedString();

                if (string.IsNullOrEmpty(value) || value.StartsWith("No translation found"))
                {
                    Debug.Log($"No translate for this txt: {value} key: {key}");
                }

                return value;
            }
        }

        Debug.Log($"No localization key found: {key} in table: {tableName}");
        return key;
    }

    public static string GetLocalizationString(string txt)
    {
        return GetLocalizedStringIgnoreCase("BallSortLanguages", txt);
    }

    // public static string GetVillageLocalizationString(long id)
    // {
    //     string itemName = LocalizationSettings.StringDatabase.GetLocalizedString("BallSortVillageData", id);

    //     if (string.IsNullOrEmpty(itemName) || itemName.StartsWith("No translation found"))
    //     {
    //         Debug.Log($"No translate for this ID: {itemName} key: {id}");
    //     }

    //     return itemName;
    // }

    // public static string GetThemeLocalizationString(string txt)
    // {
    //     return GetLocalizedStringIgnoreCase("BallSortThemeData", txt);
    // }
}
