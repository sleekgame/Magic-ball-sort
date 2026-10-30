using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Messaging;
using UnityEngine;

/// <summary>
/// One place for everything Firebase. Dependencies are checked ONCE.
/// </summary>
public static class FirebaseService
{
    public static bool IsReady { get; private set; }
    public static FirebaseApp App { get; private set; }

    static bool messagingStarted;
    static Task<bool> initTask;

    // ---------- Core init ----------
    public static Task<bool> InitAsync()
    {
        if (IsReady) return Task.FromResult(true);
        if (initTask != null && !initTask.IsCompleted) return initTask; // already running
        initTask = InitInternal();
        return initTask;
    }

    static async Task<bool> InitInternal()
    {
        try
        {
            var status = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (status != DependencyStatus.Available)
            {
                Debug.LogWarning("Firebase dependencies failed: " + status);
                return false;
            }

            App = FirebaseApp.DefaultInstance;
            IsReady = true;
            Debug.Log("Firebase initialized");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Firebase init failed: " + e);
            return false;
        }
    }

    // ---------- Crashlytics + Analytics ----------
    public static void ConfigureCollection(bool crashlytics, bool analytics)
    {
        if (!IsReady) return;
        Crashlytics.IsCrashlyticsCollectionEnabled = crashlytics;
        FirebaseAnalytics.SetAnalyticsCollectionEnabled(analytics);
    }

    public static void LogEvent(string name)
    {
        if (IsReady) FirebaseAnalytics.LogEvent(name);
    }

    public static void LogEvent(string name, string param, string value)
    {
        if (IsReady) FirebaseAnalytics.LogEvent(name, param, value);
    }

    // ---------- Cloud Messaging (push) ----------
    public static async void InitMessaging(string topic = "all")
    {
        if (!IsReady || messagingStarted) return;
        messagingStarted = true;

        try
        {
            FirebaseMessaging.TokenReceived += OnTokenReceived;
            FirebaseMessaging.MessageReceived += OnMessageReceived;

            await FirebaseMessaging.RequestPermissionAsync(); // Android 13+ / iOS
            if (!string.IsNullOrEmpty(topic))
                await FirebaseMessaging.SubscribeAsync(topic);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Messaging init error: " + e);
        }
    }

    static void OnTokenReceived(object sender, TokenReceivedEventArgs e)
    {
        Debug.Log("FCM token: " + e.Token);
    }

    static void OnMessageReceived(object sender, MessageReceivedEventArgs e)
    {
        Debug.Log("FCM message from: " + e.Message.From);
    }
}
