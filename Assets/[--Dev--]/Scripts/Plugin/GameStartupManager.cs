using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

using Firebase;
using Firebase.RemoteConfig;

using GoogleMobileAds.Api;
using Google.Play.AppUpdate;
using Firebase.Crashlytics;
using UnityEditor.Analytics;
using Firebase.Analytics;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization;

[Serializable]
public class AdSetting
{
    public int LevelCound_On_Ads_Start;
    public string AppOpen;
    public string Banner;
    public string Interstitial;
    public string Rewarded;
    public string Native;
}

[Serializable]
public class RemoteConfigData
{
    public AdSetting AdSetting;
}

public class GameStartupManager : MonoBehaviour
{
    public static Action OnBannerUiShow, OnBannerUiHide;

    public static GameStartupManager Instance;

    [Header("UI")]
    public Slider progressBar;
    public TMPro.TextMeshProUGUI progressText;

    [Header("Scene")]
    public string nextScene = "Home";

    float progress;
    public RemoteConfigData configData;

    BannerView banner;
    InterstitialAd interstitial;
    RewardedAd rewarded;
    AppOpenAd appOpen;

    Queue<Action> adLoadQueue = new Queue<Action>();

    bool adsReady = false;

    public static DateTime lastInterstitialTime;
    public int appOpenDelaySeconds = 10; // change delay here

    public bool TestMode;

    private AppUpdateManager appUpdateManager;

    [SerializeField] bool IsAnalyticsEnabled = false;

    public static float GetBannerHight() => Instance.banner.GetHeightInPixels();

    void OnEnable()
    {
        StaticData.RemoveAdCallBackAction += RemoveAdCallBack;
    }

    void OnDisable()
    {
        StaticData.RemoveAdCallBackAction -= RemoveAdCallBack;
    }
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        StartCoroutine(ChangeLanguageCR());
    }


    IEnumerator ChangeLanguageCR()
    {
        yield return LoadSavedLanguageCoroutine();

    }

    public static IEnumerator LoadSavedLanguageCoroutine()
    {
        yield return LocalizationSettings.InitializationOperation;

        string savedCode = PlayerPrefs.GetString("SelectedLanguageCode", "");
        if (string.IsNullOrEmpty(savedCode)) yield break;

        var availableLocales = LocalizationSettings.AvailableLocales.Locales;

        for (int i = 0; i < availableLocales.Count; i++)
        {
            Locale locale = availableLocales[i];

            if (locale != null && locale.Identifier.Code == savedCode)
            {
                LocalizationSettings.SelectedLocale = locale;
                yield break;
            }
        }
    }

    void Start()
    {
        StartCoroutine(StartGame());
       #if UNITY_ANDROID && !UNITY_EDITOR
        CheckPrivateDNS();
#endif
    }
     private void CheckPrivateDNS()
    {
        try
        {
            using (AndroidJavaClass settingsGlobal =
                   new AndroidJavaClass("android.provider.Settings$Global"))
            using (AndroidJavaClass unityPlayer =
                   new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity =
                    unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

                AndroidJavaObject resolver =
                    activity.Call<AndroidJavaObject>("getContentResolver");

                string dnsMode = settingsGlobal.CallStatic<string>(
                    "getString",
                    resolver,
                    "private_dns_mode"
                );

                if (!string.IsNullOrEmpty(dnsMode) &&
                    dnsMode.ToLower() != "off")
                {
                    ShowPopup(activity);
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.Log("DNS Check Error: " + e.Message);
        }
    }

    private void ShowPopup(AndroidJavaObject activity)
    {
        activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            AndroidJavaObject builder =
                new AndroidJavaObject(
                    "android.app.AlertDialog$Builder",
                    activity);

            builder.Call<AndroidJavaObject>("setTitle",
                "Private DNS Detected");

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

            builder.Call<AndroidJavaObject>(
                "setPositiveButton",
                "Open Settings",
                new DialogClickListener(activity));

            builder.Call<AndroidJavaObject>(
                "setNegativeButton",
                "Later",
                null);

            AndroidJavaObject dialog = builder.Call<AndroidJavaObject>("create");
            dialog.Call("show");
        }));
    }

    bool HasInternet()
    {
        return Application.internetReachability != NetworkReachability.NotReachable;
    }

    IEnumerator StartGame()
    {
        Application.targetFrameRate = 90;
        Application.backgroundLoadingPriority = ThreadPriority.High;

        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        yield return new WaitForEndOfFrame();
        UpdateProgress(5);


#if UNITY_ANDROID && !UNITY_EDITOR

        if (HasInternet())
        {
            Debug.Log("<color=Green>Checking for game updates...</color>");
            appUpdateManager = new AppUpdateManager();
            CheckForUpdate();
        }
#endif


        yield return new WaitForEndOfFrame();
        UpdateProgress(10);


        // Firebase Init

        if (HasInternet())
        {
            var dependency = FirebaseApp.CheckAndFixDependenciesAsync();
            yield return new WaitUntil(() => dependency.IsCompleted);

            if (dependency.Result != DependencyStatus.Available)
            {
                Debug.LogError("Firebase dependency error");
                yield break;
            }
        }

        UpdateProgress(20);
        if (HasInternet())
        {
            Crashlytics.IsCrashlyticsCollectionEnabled = IsAnalyticsEnabled;
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(IsAnalyticsEnabled);

            // Remote Config Fetch
            var fetchTask = FirebaseRemoteConfig.DefaultInstance.FetchAsync(TimeSpan.Zero);
            yield return new WaitUntil(() => fetchTask.IsCompleted);

            var activateTask = FirebaseRemoteConfig.DefaultInstance.ActivateAsync();
            yield return new WaitUntil(() => activateTask.IsCompleted);


            string key = TestMode ? "Ad_Test_Android" : "Ad_Manager_Android";

            string json = FirebaseRemoteConfig.DefaultInstance
                .GetValue(key).StringValue;

            configData = JsonUtility.FromJson<RemoteConfigData>(json);
            Debug.Log("Remote Config fetched and activated " + json.ToString());
        }

        UpdateProgress(40);

        if (HasInternet())
        {

            // AdMob Init
            MobileAds.RaiseAdEventsOnUnityMainThread = true;

            adsReady = false;

            MobileAds.Initialize(init =>
            {
                adsReady = true;
            });

            yield return new WaitUntil(() => adsReady);
        }

        UpdateProgress(55);
        if (HasInternet())
        {
            PrepareAdQueue();
            StartCoroutine(ProcessAdQueue());
        }

        yield return StartCoroutine(LoadNextScene());
    }

    #region CheckGameUpdate
    void CheckForUpdate()
    {
        var appUpdateInfoOperation = appUpdateManager.GetAppUpdateInfo();

        appUpdateInfoOperation.Completed += (operation) =>
        {
            if (operation.Error != AppUpdateErrorCode.NoError)
            {
                Debug.Log("Update check failed: " + operation.Error);
                return;
            }

            var appUpdateInfo = operation.GetResult();

            if (appUpdateInfo.UpdateAvailability == UpdateAvailability.UpdateAvailable)
            {
                StartUpdate(appUpdateInfo);
            }
        };
    }

    void StartUpdate(AppUpdateInfo info)
    {
        appUpdateManager.StartUpdate(
            info,
            AppUpdateOptions.ImmediateAppUpdateOptions()
        );
    }

    #endregion

    void PrepareAdQueue()
    {
        adLoadQueue.Enqueue(LoadBanner);
        adLoadQueue.Enqueue(LoadInterstitial);
        adLoadQueue.Enqueue(LoadAppOpen);
        adLoadQueue.Enqueue(LoadRewarded);
    }

    IEnumerator ProcessAdQueue()
    {
        while (adLoadQueue.Count > 0)
        {
            Action loadAd = adLoadQueue.Dequeue();

            loadAd?.Invoke();

            yield return new WaitForSeconds(0.4f); // prevents device spike
        }
    }


    #region Banner
    public static bool IsBannerON = false;
    public void LoadBanner()
    {

        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
            return;
        }

        OnBannerUiHide?.Invoke();

        if (!HasInternet() && banner != null && !adsReady) return;

        banner?.Destroy();
        banner = null;
        banner = new BannerView(configData.AdSetting.Banner,
            AdSize.Banner, AdPosition.Bottom);

        banner.LoadAd(new AdRequest());
        BannerHandle(banner);


        if (SceneManager.GetActiveScene().name == "Home" || SceneManager.GetActiveScene().name == "Game")
            banner.Show();
        else
            banner.Hide();
        OnBannerUiShow?.Invoke();

        IsBannerON = true;
    }

    public void ShowBanner()
    {
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
            return;
        }
        if (banner != null && !IsBannerON)
        {
            IsBannerON = true;
            banner.Show();

            // Todo if banner has so need to move up the bottom container, add this code
            Debug.Log("VVV Invoking Banner UI Show Event");
            OnBannerUiShow?.Invoke();

        }
        else
        {
            IsBannerON = false;
            LoadBanner();
        }
    }

    public void HideBanner()
    {
        IsBannerON = false;
        if (banner != null)
            banner.Hide();
            

            Debug.Log("VVV Invoking Banner UI Hide Event");
        OnBannerUiHide?.Invoke();
    }

    void BannerHandle(BannerView bannerView)
    {
        bannerView.OnBannerAdLoaded += () =>
{
    // Raised when an ad is loaded into the banner view.
};
        bannerView.OnBannerAdLoadFailed += (LoadAdError error) =>
        {
            IsBannerON = false;
            // Raised when an ad fails to load into the banner view.
        };
        bannerView.OnAdPaid += (AdValue adValue) =>
        {
            // Raised when the ad is estimated to have earned money.
        };
        bannerView.OnAdImpressionRecorded += () =>
        {
            // Raised when an impression is recorded for an ad.
        };
        bannerView.OnAdClicked += () =>
        {
            // Raised when a click is recorded for an ad.
        };
        bannerView.OnAdFullScreenContentOpened += () =>
        {

            // Raised when an ad opened full screen content.
        };
        bannerView.OnAdFullScreenContentClosed += () =>
        {
            IsBannerON = false;
            // Raised when the ad closed full screen content.
        };
    }

    #endregion

    #region Interstitial

    void LoadInterstitial()
    {
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
            return;
        }
        if (!HasInternet() && interstitial != null && !adsReady) return;
        Debug.Log("Loading Interstitial Ad...");

        InterstitialAd.Load(configData.AdSetting.Interstitial,
        new AdRequest(),
        (ad, error) =>
        {
            Debug.Log("Interstitial Ad Load Callback: " + (error == null ? "Success" : "Failed - " + error.GetMessage()));

            if (error == null)
            {
                interstitial = ad;
                InterstialeHandle(ad);
            }
        });
    }


    void InterstialeHandle(InterstitialAd interstitialAd)
    {
        interstitialAd.OnAdPaid += (AdValue adValue) =>
{
    // Raised when the ad is estimated to have earned money.
};
        interstitialAd.OnAdImpressionRecorded += () =>
        {
            // Raised when an impression is recorded for an ad.
        };
        interstitialAd.OnAdClicked += () =>
        {
            // Raised when a click is recorded for an ad.
        };
        interstitialAd.OnAdFullScreenContentOpened += () =>
        {
            // Raised when the ad opened full screen content.
        };
        interstitialAd.OnAdFullScreenContentClosed += () =>
        {
            lastInterstitialTime = DateTime.Now;
            // Raised when the ad closed full screen content.
        };
        interstitialAd.OnAdFullScreenContentFailed += (AdError error) =>
        {
            // Raised when the ad failed to open full screen content.
        };
    }

    public void ShowInterstitial(Action action = null)
    {
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
                action?.Invoke();

            return;
        }
        Debug.Log("Attempting to show Interstitial Ad...");
        if (interstitial != null && interstitial.CanShowAd())
        {
            Debug.Log("Showing Interstitial Ad...");
            interstitial.Show();

            interstitial.OnAdFullScreenContentClosed += () =>
            {
                interstitial = null;
                Invoke(nameof(LoadInterstitial), 2f);

                action?.Invoke();
            };
        }
        else
        {
            Invoke(nameof(LoadInterstitial), 2f);
            action?.Invoke();
        }
    }

    #endregion

    #region Rewarded
    bool isRewardedAdloading = false;
    void LoadRewarded()
    {
        if (!HasInternet() && rewarded != null && !adsReady) return;
        Debug.Log("Loading Rewarded Ad...");
        if (isRewardedAdloading)
            return;
        isRewardedAdloading = true;

        RewardedAd.Load(configData.AdSetting.Rewarded,
        new AdRequest(),
        (ad, error) =>
        {
            Debug.Log("Rewarded Ad Load Callback: " + (error == null ? "Success" : "Failed - " + error.GetMessage()));
            if (error == null)
            {
                Rewaredhandler(ad);
                rewarded = ad;
            }
            else
                isRewardedAdloading = false;
        });
    }

    void Rewaredhandler(RewardedAd _rewarded)
    {
        _rewarded.OnAdPaid += (AdValue adValue) =>
 {
     // Raised when the ad is estimated to have earned money.
 };
        _rewarded.OnAdImpressionRecorded += () =>
        {
            // Raised when an impression is recorded for an ad.
        };
        _rewarded.OnAdClicked += () =>
        {
            // Raised when a click is recorded for an ad.
        };
        _rewarded.OnAdFullScreenContentOpened += () =>
        {
            // Raised when the ad opened full screen content.
        };
        _rewarded.OnAdFullScreenContentClosed += () =>
        {
            isRewardedAdloading = false;
            lastInterstitialTime = DateTime.Now;
            // Raised when the ad closed full screen content.
        };
        _rewarded.OnAdFullScreenContentFailed += (AdError error) =>
        {
            isRewardedAdloading = false;
            // Raised when the ad failed to open full screen content.
        };
    }

    Action OnSuccessReward;
    public void ShowRewarded(Action reward)
    {
        if (!HasInternet())
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }

        Debug.Log("Attempting to show Rewarded Ad...");
        LoadingManager.OnLoadingScreenToggle?.Invoke(true);

        OnSuccessReward = reward;
        if (rewarded != null && rewarded.CanShowAd())
        {
            Debug.Log("Showing Rewarded Ad...");
            rewarded.Show(r =>
            {
                StartCoroutine(CallToRewardAction());
            });

        }
        else
        {
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
            LoadRewarded();

            Debug.LogWarning("Rewarded Ad is not ready yet.");
            StaticData.MassageAction?.Invoke("Ad is not ready yet");

        }
    }

    #endregion

    #region AppOpen

    void LoadAppOpen()
    {
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
            return;
        }
        if (!HasInternet() && appOpen != null && !adsReady) return;
        Debug.Log("Loading App Open Ad...");

        AppOpenAd.Load(configData.AdSetting.AppOpen,
        new AdRequest(),
        (ad, error) =>
        {
            if (error == null)
                appOpen = ad;
        });
    }

    public void ShowAppOpen()
    {
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
            return;
        }
        if (appOpen != null)
        {
            appOpen.Show();
            LoadAppOpen();
        }
    }

    void OnApplicationPause(bool pause)
    {
        if (!pause && adsReady)
        {
            Invoke(nameof(ShowAdIfAvailable), 0.5f);
        }
    }



    public void ShowAdIfAvailable()
    {
        if (appOpen != null && CanShowAppOpenAd())
        {
            appOpen.Show();
            appOpen.OnAdFullScreenContentClosed += () =>
            {
                appOpen = null;
                Invoke(nameof(LoadAppOpen), 2f);
            };
        }
        else
        {
            Invoke(nameof(LoadAppOpen), 2f);
        }
    }

    #endregion

    IEnumerator LoadNextScene()
    {
        AsyncOperation scene = SceneManager.LoadSceneAsync(nextScene);
        scene.allowSceneActivation = false;

        float displayedProgress = 60f;

        while (!scene.isDone)
        {
            float targetProgress = 60 + (scene.progress / 0.9f) * 40f;

            // smooth constant movement
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, 40f * Time.deltaTime);

            UpdateProgress(displayedProgress);

            if (scene.progress >= 0.9f && displayedProgress >= 99f)
            {
                UpdateProgress(100);
                yield return new WaitForSeconds(0.2f);

                scene.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    void UpdateProgress(float value)
    {
        progress = value;

        if (progressBar)
            progressBar.value = progress / 100f;

        if (progressText)
            progressText.text = Mathf.RoundToInt(progress) + "%";
    }

    public IEnumerator CallToRewardAction()
    {
        yield return new WaitForEndOfFrame();
        yield return new WaitForSeconds(0.5f);
        OnSuccessReward?.Invoke();
        OnSuccessReward = null;
        LoadRewarded();
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
    }

    public bool CanShowAppOpenAd()
    {
        double secondsPassed = (DateTime.Now - lastInterstitialTime).TotalSeconds;

        if (secondsPassed < appOpenDelaySeconds)
        {
            Debug.Log("App Open Ad blocked due to cooldown");
            return false;
        }

        return true;
    }

    #region Splash Ad (Daily Reward)
    private const string SPLASH_AD_KEY = "LastSplashAdDate";

    public void ShowSplashAd(Action onAdComplete = null)
    {
        // Check if splash ad has already been shown today
        if (!CanShowSplashAd())
        {
            Debug.Log("Splash ad already shown today");
            onAdComplete?.Invoke();
            return;
        }
        // // Show the interstitial ad
        // ShowInterstitial(() =>
        // {
        //     // Mark that splash ad has been shown today
        //     PlayerPrefs.SetString(SPLASH_AD_KEY, DateTime.Now.Date.ToString("yyyy-MM-dd"));
        //     PlayerPrefs.Save();

        //     Debug.Log("Splash ad shown and marked as shown today");
        //     onAdComplete?.Invoke();
        // });
    }

    private bool CanShowSplashAd()
    {
        string lastShownDate = PlayerPrefs.GetString(SPLASH_AD_KEY, "");

        if (string.IsNullOrEmpty(lastShownDate))
            return true; // First time, can show

        if (!DateTime.TryParse(lastShownDate, out DateTime lastDate))
            return true; // Invalid date, can show

        // Check if different day
        return DateTime.Now.Date > lastDate.Date;
    }


    void RemoveAdCallBack()
    {
        Debug.Log("RemoveAdCallBack invoked in GameStartupManager.");
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, invoking banner hide.");
            HideBanner();
            Debug.Log("Ads are removed, invoking interstitial and app open hide.");

            if (interstitial != null)
                interstitial.Destroy();

            if (appOpen != null)
                appOpen.Destroy();
            interstitial = null;
            appOpen = null;
        }
    }

    #endregion
}

public class DialogClickListener : AndroidJavaProxy
{
    private AndroidJavaObject activity;

    public DialogClickListener(AndroidJavaObject activity)
        : base("android.content.DialogInterface$OnClickListener")
    {
        this.activity = activity;
    }

    public void onClick(AndroidJavaObject dialog, int which)
    {
        AndroidJavaObject intent =
            new AndroidJavaObject(
                "android.content.Intent",
                "android.settings.WIRELESS_SETTINGS");

        activity.Call("startActivity", intent);
    }
}