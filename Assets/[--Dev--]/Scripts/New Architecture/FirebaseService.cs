using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Messaging;
using Firebase.RemoteConfig;
using UnityEngine;

/// <summary>
/// One place for everything Firebase. Dependencies are checked ONCE.
/// </summary>
public static class FirebaseService
{
    public static bool IsReady { get; private set; }
    public static FirebaseApp App { get; private set; }
    public static RemoteConfigData AdConfig { get; private set; }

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

    // ---------- Remote Config ----------
    /// <param name="timeoutMs">Never block the splash longer than this.</param>
    public static async Task FetchRemoteConfigAsync(string key, TimeSpan cacheExpiration, int timeoutMs = 5000)
    {

        Debug.Log("Fetching remote config for key: " + key + ", cache expiration: " + cacheExpiration + ", timeout: " + timeoutMs);
        if (!IsReady) return;
Debug.Log("Firebase ready: " + IsReady);
        try
        {
            Debug.Log("Fetching remote config...");
            var rc = FirebaseRemoteConfig.DefaultInstance;
            var fetch = rc.FetchAsync(cacheExpiration);
            var finished = await Task.WhenAny(fetch, Task.Delay(timeoutMs));

            if (finished == fetch && fetch.Status == TaskStatus.RanToCompletion)
                await rc.ActivateAsync();
            else
                Debug.LogWarning("Remote config fetch timed out / failed. Using last cached values.");

            // Even if fetch failed we still read the last activated values.
            string json = rc.GetValue(key).StringValue;
            if (!string.IsNullOrEmpty(json))
            {
                AdConfig = JsonUtility.FromJson<RemoteConfigData>(json);
                Debug.Log("Remote config loaded: " + json);
            }
            else
            {
                Debug.LogWarning("Remote config key not found: " + key);
            }   
        }
        catch (Exception e)
        {
            
            Debug.LogWarning("Remote config error: " + e);
        }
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
