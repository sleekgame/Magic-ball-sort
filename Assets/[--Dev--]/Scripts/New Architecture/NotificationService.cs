using System;
using System.Collections;

#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
using UnityEngine.Android;
#endif

/// <summary>
/// Local notifications from Unity (Unity Mobile Notifications package).
/// Remote push is handled by FirebaseService.InitMessaging().
/// </summary>
public static class NotificationService
{
    public const string ChannelId = "default_channel";

    public static IEnumerator InitRoutine()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var channel = new AndroidNotificationChannel
        {
            Id = ChannelId,
            Name = "General",
            Importance = Importance.Default,
            Description = "Game notifications"
        };
        AndroidNotificationCenter.RegisterNotificationChannel(channel);

        // Android 13+ runtime permission (does nothing harmful on older versions)
        if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
            Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
#endif
        yield return null;
    }

    /// <summary>Schedules a repeating daily reminder. Icon ids must exist in Project Settings > Mobile Notifications.</summary>
    public static void ScheduleDailyReminder(string title, string text, int hour = 18)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.CancelAllScheduledNotifications();

        var now = DateTime.Now;
        var fire = new DateTime(now.Year, now.Month, now.Day, hour, 0, 0);
        if (fire <= now) fire = fire.AddDays(1);

        var n = new AndroidNotification
        {
            Title = title,
            Text = text,
            FireTime = fire,
            RepeatInterval = TimeSpan.FromDays(1),
            SmallIcon = "icon_0",
            LargeIcon = "icon_1"
        };
        AndroidNotificationCenter.SendNotification(n, ChannelId);
#endif
    }

    public static void CancelAll()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidNotificationCenter.CancelAllScheduledNotifications();
        AndroidNotificationCenter.CancelAllDisplayedNotifications();
#endif
    }
}
