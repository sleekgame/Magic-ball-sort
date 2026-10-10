using System.Collections;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public static class LocalizationService
{
    const string PrefKey = "SelectedLanguageCode";

    /// <summary>Waits for Localization to initialize, then applies the saved language (if any).</summary>
    public static IEnumerator LoadSavedLanguageCoroutine()
    {
        yield return LocalizationSettings.InitializationOperation;

        string savedCode = PlayerPrefs.GetString(PrefKey, "");
        if (string.IsNullOrEmpty(savedCode)) yield break;

        var locales = LocalizationSettings.AvailableLocales.Locales;
        for (int i = 0; i < locales.Count; i++)
        {
            if (locales[i] != null && locales[i].Identifier.Code == savedCode)
            {
                LocalizationSettings.SelectedLocale = locales[i];
                yield break;
            }
        }
    }

    /// <summary>Call this from your language-selection UI.</summary>
    public static void SetLanguage(Locale locale)
    {
        if (locale == null) return;
        LocalizationSettings.SelectedLocale = locale;
        PlayerPrefs.SetString(PrefKey, locale.Identifier.Code);
        PlayerPrefs.Save();
    }
}
