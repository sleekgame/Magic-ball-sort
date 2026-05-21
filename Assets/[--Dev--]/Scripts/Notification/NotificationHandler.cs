using System;
using UnityEngine;
using UnityEngine.Android;

#if UNITY_IOS
using Unity.Notifications.iOS;
#endif
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

public class NotificationHandler : MonoBehaviour
{
    private const string INSTALL_DATE_KEY = "AppInstallDate";

    public enum TimeSlot
    {
        Morning_11_30,
        Evening_18_30, // 06:30 PM
        Night_21_00    // 09:00 PM
    }

    public void Init()
    {
        Application.runInBackground = false;
        CancelAllNotifications();
    }

    private void CancelAllNotifications()
    {
#if UNITY_ANDROID
        AndroidNotificationCenter.CancelAllScheduledNotifications();
        AndroidNotificationCenter.CancelAllDisplayedNotifications();
#elif UNITY_IOS
        iOSNotificationCenter.RemoveAllScheduledNotifications();
        iOSNotificationCenter.RemoveAllDeliveredNotifications();
        iOSNotificationCenter.ApplicationBadge = 0; 
#endif
    }

    private void Start()
    {

if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
{
    Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
}        Debug.Log("NotificationHandler initialized.");
        if (!PlayerPrefs.HasKey(INSTALL_DATE_KEY))
        {
            PlayerPrefs.SetString(INSTALL_DATE_KEY, DateTime.Now.ToString("O"));
            PlayerPrefs.Save();
        }
    }

    void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            int daysSinceInstall = GetDaysSinceInstall();

            Debug.Log($"App paused. Days since install: {daysSinceInstall}");

            if (daysSinceInstall == 0)
            {
                ScheduleInstallDayNotifications();
            }

            ScheduleWeekNotifications(daysSinceInstall);
        }
        else
        {
            Init();
        }
    }

    private int GetDaysSinceInstall()
    {
        if (!PlayerPrefs.HasKey(INSTALL_DATE_KEY)) return 0;
        DateTime installDate = DateTime.Parse(PlayerPrefs.GetString(INSTALL_DATE_KEY));
        return (DateTime.Now.Date - installDate.Date).Days;
    }

    public void ScheduleInstallDayNotifications()
    {
        // Scheduled for the first day of install to keep the user engaged
        ScheduleCustom(1001, "🧪 Need an extra tube? 💡", "That level looks tricky! Use a free tube to help you sort those colors.", DateTime.Now.AddHours(2), 0, 0);
        ScheduleCustom(1002, "🌈 Evening Color Sort 🎾", "Time to unwind. Pour some balls and relax your mind.", DateTime.Now.AddHours(4), 0, 1);
        ScheduleCustom(1003, "🌕 One Last Pour? 💤", "Just 2 minutes to clear one puzzle before bed. Can you match them all?", DateTime.Now.AddHours(8), 0, 2);
    }

    public void ScheduleWeekNotifications(int daysSinceInstall)
    {
        var now = DateTime.Now;
        int startDayOffset = (daysSinceInstall == 0) ? 1 : 0;

        for (int dayOffset = startDayOffset; dayOffset < 7; dayOffset++)
        {
            DateTime targetDate = now.AddDays(dayOffset);
            int dayOfWeek = (int)targetDate.DayOfWeek;

            ScheduleTimeSlot(targetDate, 11, 30, dayOfWeek, dayOffset, TimeSlot.Morning_11_30);
            ScheduleTimeSlot(targetDate, 18, 30, dayOfWeek, dayOffset, TimeSlot.Evening_18_30);
            ScheduleTimeSlot(targetDate, 21, 00, dayOfWeek, dayOffset, TimeSlot.Night_21_00);
        }
    }

    void ScheduleTimeSlot(DateTime targetDate, int hour, int minute, int dayOfWeek, int dayOffset, TimeSlot slot)
    {
        DateTime exactTarget = new DateTime(targetDate.Year, targetDate.Month, targetDate.Day, hour, minute, 0);

        if (exactTarget <= DateTime.Now) return;

        NotificationContent content = GetNotificationContent(dayOfWeek, slot);

        if (content != null)
        {
            int uniqueId = (dayOffset * 10) + (int)slot;
            ScheduleCustom(uniqueId, content.Title, content.Message, exactTarget, dayOfWeek, (int)slot);
        }
    }

    void EnsureChannel()
    {
#if UNITY_ANDROID
        var channel = new AndroidNotificationChannel()
        {
            Id = "ball_sort_channel",
            Name = "Game Reminders",
            Importance = Importance.Default,
            Description = "Ball sort puzzles and rewards",
        };
        AndroidNotificationCenter.RegisterNotificationChannel(channel);
#endif
    }

    public void ScheduleCustom(int id, string title, string message, DateTime fireTime, int day, int contentIndex)
    {
        if (fireTime < DateTime.Now) return;

#if UNITY_ANDROID
        EnsureChannel();
        var notification = new AndroidNotification();
        notification.Title = title;
        notification.Text = message;
        notification.FireTime = fireTime;
        notification.Style = NotificationStyle.BigTextStyle;
        notification.ShouldAutoCancel = true;
        notification.SmallIcon = "icon_0";
        notification.IntentData = $"{day}_{contentIndex}";
        AndroidNotificationCenter.SendNotificationWithExplicitID(notification, "ball_sort_channel", id);
#endif

#if UNITY_IOS
        var trigger = new iOSNotificationCalendarTrigger()
        {
            Year = fireTime.Year, Month = fireTime.Month, Day = fireTime.Day,
            Hour = fireTime.Hour, Minute = fireTime.Minute, Second = fireTime.Second,
            Repeats = false
        };
        var notif = new iOSNotification()
        {
            Identifier = id.ToString(),
            Title = title,
            Body = message, 
            ShowInForeground = true,
            ForegroundPresentationOption = PresentationOption.Alert | PresentationOption.Sound,
            Trigger = trigger,
            Data = $"{day}_{contentIndex}"
        };
        iOSNotificationCenter.ScheduleNotification(notif);
#endif

        Debug.Log($"Scheduled Notification: {title} at {fireTime}");
    }

    NotificationContent GetNotificationContent(int dayOfWeek, TimeSlot slot)
    {
        switch (dayOfWeek)
        {
            case 0: // SUNDAY
                if (slot == TimeSlot.Morning_11_30) return new NotificationContent("🧠 Are you a Logic Master?", "Only 5% of players can sort this puzzle. Prove your IQ today!");
                else if (slot == TimeSlot.Evening_18_30) return new NotificationContent("🌈 Sunday Chill", "Wind down by sorting some bright colors. It's therapy for your brain!");
                else return new NotificationContent("💤 Sunday Sleepy Sort", "Just one more tube before bed. Relaxing colors for a better sleep.");

            case 1: // MONDAY
                if (slot == TimeSlot.Morning_11_30) return null;
                if (slot == TimeSlot.Evening_18_30) return new NotificationContent("🧪 Sort the Monday Blues away!", "Nothing is more satisfying than a perfectly sorted tube.");
                else return new NotificationContent("🧠 Brain Check", "Still sharp after a long day? Try to clear a few puzzles before sleep!");

            case 2: // TUESDAY
                if (slot == TimeSlot.Morning_11_30) return null;
                if (slot == TimeSlot.Evening_18_30) return new NotificationContent("🌈 Double the Colors!", "New puzzles are live! Can you match the patterns in record time? 🎾");
                else return new NotificationContent("🧐 Too hard for you?", "This puzzle is a known brain-buster. Do you have the strategy to solve it?");

            case 3: // WEDNESDAY
                if (slot == TimeSlot.Morning_11_30) return null;
                if (slot == TimeSlot.Evening_18_30) return new NotificationContent("🛠️ Mid-Week Logic", "The tubes are messy! Come organize them and clear your mind.");
                else return new NotificationContent("🥱 The 'One-More-Pour' Club", "Just one quick sort before bed. We promise!");

            case 4: // THURSDAY
                if (slot == TimeSlot.Morning_11_30) return null;
                if (slot == TimeSlot.Evening_18_30) return new NotificationContent("✨ New Rewards Waiting!", "Earn enough stars to unlock exclusive ball sets! Keep sorting to win.");
                else return new NotificationContent("🌕 Midnight Sorter", "Quiet night... the perfect time for a high-IQ puzzle.");

            case 5: // FRIDAY
                if (slot == TimeSlot.Morning_11_30) return null;
                if (slot == TimeSlot.Evening_18_30) return new NotificationContent("🎉 Weekend Warm-up!", "Kick off the weekend with some satisfying color pouring!");
                else return new NotificationContent("⚡ Friday Color Fever", "One smart pour can solve the whole puzzle. Try it now!");

            case 6: // SATURDAY
                if (slot == TimeSlot.Morning_11_30) return new NotificationContent("🏺 New Theme Unlocked?", "Your Saturday gift might be waiting! A new background theme is just a few taps away.");
                else if (slot == TimeSlot.Evening_18_30) return new NotificationContent("🧠 IQ Challenge", "This weekend puzzle requires a 120+ IQ. Are you the ultimate sorter?");
                else return new NotificationContent("🎁 Weekend Mystery Tube", "Tap to see what's inside your Saturday Reward!");
        }

        return new NotificationContent("🌈 Ready to Sort?", "The tubes are waiting! Jump in and match those colors.");
    }
}

[System.Serializable]
public class NotificationContent
{
    public string Title;
    public string Message;

    public NotificationContent(string title, string message)
    {
        Title = title;
        Message = message;
    }
}