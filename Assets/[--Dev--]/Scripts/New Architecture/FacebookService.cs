using UnityEngine;
using Facebook.Unity;

public static class FacebookService
{
    /// <summary>Non-blocking. The SDK calls back by itself when ready.</summary>
    public static void Init()
    {
        if (!FB.IsInitialized)
            FB.Init(OnInitComplete, OnHideUnity);
        else
            Activate();
    }

    static void OnInitComplete()
    {
        if (FB.IsInitialized) Activate();
        else AppLog.W("Failed to initialize the Facebook SDK");
    }

    static void Activate()
    {
        FB.ActivateApp();
        FB.Mobile.SetAutoLogAppEventsEnabled(true);
        FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
        FB.Mobile.SetAdvertiserTrackingEnabled(true);
    }

    static void OnHideUnity(bool isGameShown)
    {
        Time.timeScale = isGameShown ? 1f : 0f;
    }
}
