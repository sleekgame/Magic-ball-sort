using System;
using UnityEngine;

/// <summary>
/// Warns (at most once per day) when a custom Private DNS hostname is set,
/// because it can block ad requests. "Automatic" (opportunistic) is fine and is NOT warned.
/// </summary>
public static class PrivateDnsChecker
{
    const string PrefKey = "PrivateDnsWarnDate";

    public static void CheckAndWarn()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (PlayerPrefs.GetString(PrefKey, "") == today) return;

            using (var settingsGlobal = new AndroidJavaClass("android.provider.Settings$Global"))
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                var resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                string mode = settingsGlobal.CallStatic<string>("getString", resolver, "private_dns_mode");

                if (!string.IsNullOrEmpty(mode) && mode.ToLower() == "hostname")
                {
                    PlayerPrefs.SetString(PrefKey, today);
                    ShowPopup(activity);
                }
            }
        }
        catch (Exception e)
        {
            AppLog.W("DNS check error: " + e.Message);
        }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static void ShowPopup(AndroidJavaObject activity)
    {
        activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            var builder = new AndroidJavaObject("android.app.AlertDialog$Builder", activity);

            builder.Call<AndroidJavaObject>("setTitle", "Private DNS Detected");
            builder.Call<AndroidJavaObject>("setMessage",
                "Your phone is using Private DNS.\n\n" +
                "This may block ads from loading.\n\n" +
                "To disable:\n" +
                "1. Open Settings\n" +
                "2. Network & Internet\n" +
                "3. Private DNS\n" +
                "4. Select Off or Automatic\n" +
                "5. Save changes");
            builder.Call<AndroidJavaObject>("setCancelable", false);
            builder.Call<AndroidJavaObject>("setPositiveButton", "Open Settings",
                new DialogClickListener(() => OpenSettings(activity)));
            builder.Call<AndroidJavaObject>("setNegativeButton", "Later",
                new DialogClickListener(null));

            builder.Call<AndroidJavaObject>("create").Call("show");
        }));
    }

    static void OpenSettings(AndroidJavaObject activity)
    {
        var intent = new AndroidJavaObject("android.content.Intent", "android.settings.WIRELESS_SETTINGS");
        activity.Call("startActivity", intent);
    }
#endif
}

#if UNITY_ANDROID && !UNITY_EDITOR
public class DialogClickListener : AndroidJavaProxy
{
    readonly Action onClickAction;

    public DialogClickListener(Action onClick)
        : base("android.content.DialogInterface$OnClickListener")
    {
        onClickAction = onClick;
    }

    public void onClick(AndroidJavaObject dialog, int which)
    {
        onClickAction?.Invoke();
    }
}
#endif
