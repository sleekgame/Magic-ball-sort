using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

using Firebase;
using Firebase.RemoteConfig;

using Google.Play.AppUpdate;
using Firebase.Crashlytics;
using Firebase.Analytics;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization;
using Unity.Services.LevelPlay;
using Facebook.Unity;

[Serializable]
public class AdSetting
{
    public int LevelCound_On_Ads_Start;
    public string AppKey;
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

    LevelPlayBannerAd banner;
    LevelPlayInterstitialAd interstitial;
    LevelPlayRewardedAd rewarded;

    Queue<Action> adLoadQueue = new Queue<Action>();

    bool adsReady = false;
    bool adsInitFailed = false;
    bool isInterstitialAdLoading = false;
    Action pendingInterstitialAction;
    bool rewardedEarned = false;

    public static DateTime lastInterstitialTime;
    public int appOpenDelaySeconds = 10; // change delay here

    public bool TestMode;

    private AppUpdateManager appUpdateManager;

    [SerializeField] bool IsAnalyticsEnabled = false;

    public static float GetBannerHight() => Instance != null && Instance.banner != null ? Instance.banner.GetAdSize().Height : 0f;

    void OnEnable()
    {
        StaticData.RemoveAdCallBackAction += RemoveAdCallBack;
    }

    void OnDisable()
    {
        StaticData.RemoveAdCallBackAction -= RemoveAdCallBack;
    }

    void OnDestroy()
    {
        LevelPlay.OnInitSuccess -= SdkInitializationCompletedEvent;
        LevelPlay.OnInitFailed -= SdkInitializationFailedEvent;
        banner?.DestroyAd();
        interstitial?.DestroyAd();
        rewarded?.DestroyAd();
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

         if (!FB.IsInitialized) {
        // Initialize the Facebook SDK
        FB.Init(InitCallback, OnHideUnity);
    } else {
        // Already initialized, signal an app activation App Event
        FB.ActivateApp();

        FB.Mobile.SetAdvertiserIDCollectionEnabled (true);
        FB.Mobile.SetAdvertiserIDCollectionEnabled (true);
    }

        StartCoroutine(ChangeLanguageCR());
    }

    private void InitCallback ()
{
    if (FB.IsInitialized) {
        // Signal an app activation App Event
        FB.ActivateApp();
        FB.Mobile.SetAutoLogAppEventsEnabled(true);
        FB.Mobile.SetAdvertiserIDCollectionEnabled (true);
        // Continue with Facebook SDK
        // ...
    } else {
        Debug.Log("Failed to Initialize the Facebook SDK");
    }
}

private void OnHideUnity (bool isGameShown)
{
    if (!isGameShown) {
        // Pause the game - we will need to hide
        Time.timeScale = 0;
    } else {
        // Resume the game - we're getting focus again
        Time.timeScale = 1;
    }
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


            string key = TestMode ? "Ad_Test_Android" : "Ad_Manager_Android_IronSource";

            string json = FirebaseRemoteConfig.DefaultInstance
                .GetValue(key).StringValue;

            configData = JsonUtility.FromJson<RemoteConfigData>(json);
            Debug.Log("Remote Config fetched and activated " + json.ToString());
        }

        UpdateProgress(40);

        if (HasInternet())
        {

            yield return StartCoroutine(InitializeLevelPlay());
        }

        UpdateProgress(55);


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

    IEnumerator InitializeLevelPlay()
    {
#if !UNITY_ANDROID && !UNITY_IOS
        Debug.LogWarning("LevelPlay ads are only initialized for Android/iOS builds.");
        yield break;
#else
        string appKey = GetLevelPlayAppKey();

        if (string.IsNullOrEmpty(appKey))
        {
            Debug.LogWarning("LevelPlay AppKey is missing from remote config. Add AdSetting.AppKey for ironSource.");
            yield break;
        }

        adsReady = false;
        adsInitFailed = false;

        LevelPlay.OnInitSuccess += SdkInitializationCompletedEvent;
        LevelPlay.OnInitFailed += SdkInitializationFailedEvent;

        LevelPlay.ValidateIntegration();
        LevelPlay.Init(appKey);

        float initStartTime = Time.realtimeSinceStartup;
        yield return new WaitUntil(() => adsReady || adsInitFailed || Time.realtimeSinceStartup - initStartTime > 10f);

        if (!adsReady && !adsInitFailed)
        {
            adsInitFailed = true;
            Debug.LogWarning("LevelPlay initialization timed out.");
        }
#endif
    }

    void SdkInitializationCompletedEvent(LevelPlayConfiguration config)
    {
        Debug.Log($"[LevelPlaySample] Received SdkInitializationCompletedEvent with Config: {config}");
        adsReady = true;
        adsInitFailed = false;
        if (HasInternet())
        {
            PrepareAdQueue();
            StartCoroutine(ProcessAdQueue());
        }
    }

    void SdkInitializationFailedEvent(LevelPlayInitError error)
    {
        adsReady = false;
        adsInitFailed = true;
        Debug.Log($"[LevelPlaySample] Received SdkInitializationFailedEvent with Error: {error}");
    }

    // void HandleLevelPlayInitSuccess(LevelPlayConfiguration configuration)
    // {
    //     adsReady = true;
    //     adsInitFailed = false;

    //     if (HasInternet())
    //     {
    //         PrepareAdQueue();
    //         StartCoroutine(ProcessAdQueue());
    //     }
    //     Debug.Log("LevelPlay initialized successfully: " + configuration);
    // }

    // void HandleLevelPlayInitFailed(LevelPlayInitError error)
    // {
    //     adsReady = false;
    //     adsInitFailed = true;
    //     Debug.LogError("LevelPlay initialization failed: " + error);
    // }

    string GetLevelPlayAppKey()
    {
        string appKey = configData?.AdSetting?.AppKey;

        if (string.IsNullOrEmpty(appKey))
            appKey = configData?.AdSetting?.AppOpen;

        return appKey;
    }

    bool CanLoadAds()
    {
        return HasInternet() && adsReady && configData != null && configData.AdSetting != null;
    }

    bool HasAdUnit(string adUnitId, string adType)
    {
        if (!string.IsNullOrEmpty(adUnitId))
            return true;

        Debug.LogWarning("LevelPlay " + adType + " ad unit id is missing from remote config.");
        return false;
    }

    bool ShouldShowBannerInCurrentScene()
    {
        string activeScene = SceneManager.GetActiveScene().name;
        return activeScene == "Home" || activeScene == "Game";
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

        if (!CanLoadAds() || !HasAdUnit(configData.AdSetting.Banner, "banner"))
            return;

        banner?.DestroyAd();
        banner = null;


        IsBannerON = ShouldShowBannerInCurrentScene();

        Debug.Log("Loading LevelPlay banner ad...");

        // Create Banner object

        var configBuilder = new LevelPlayBannerAd.Config.Builder();
        configBuilder.SetSize(LevelPlayAdSize.BANNER);
        configBuilder.SetPosition(LevelPlayBannerPosition.BottomCenter);
        configBuilder.SetRespectSafeArea(false);
        banner = new LevelPlayBannerAd(configData.AdSetting.Banner, configBuilder.Build());

        // LevelPlayBannerPosition bannerAd = LevelPlayBannerPosition.BottomCenter;
        // banner = new LevelPlayBannerAd(configData.AdSetting.Banner);


        // Register to Banner events
        banner.OnAdLoaded += BannerOnAdLoadedEvent;
        banner.OnAdLoadFailed += BannerOnAdLoadFailedEvent;
        banner.OnAdDisplayed += BannerOnAdDisplayedEvent;
        banner.OnAdDisplayFailed += BannerOnAdDisplayFailedEvent;
        banner.OnAdClicked += BannerOnAdClickedEvent;
        banner.OnAdCollapsed += BannerOnAdCollapsedEvent;
        banner.OnAdLeftApplication += BannerOnAdLeftApplicationEvent;
        banner.OnAdExpanded += BannerOnAdExpandedEvent;
        banner.OnAdImpressionDataReady += BannerOnAdImpressionDataReadyEvent;

        banner.LoadAd();
    }

    public void ShowBanner()
    {
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
            return;
        }

        if (banner != null)
        {
            IsBannerON = true;
            banner.ShowAd();

            Debug.Log("VVV Invoking Banner UI Show Event");
            OnBannerUiShow?.Invoke();
        }
        else
        {
            LoadBanner();
        }
    }

    public void HideBanner()
    {
        IsBannerON = false;
        if (banner != null)
            banner.HideAd();

        Debug.Log("VVV Invoking Banner UI Hide Event");
        OnBannerUiHide?.Invoke();
    }

    void BannerHandle(LevelPlayBannerAd bannerAd)
    {
        // bannerAd.OnAdLoaded += adInfo =>
        // {
        //     Debug.Log("LevelPlay banner loaded: " + adInfo);

        //     if (ShouldShowBannerInCurrentScene() && IsBannerON)
        //     {
        //         bannerAd.ShowAd();
        //         OnBannerUiShow?.Invoke();
        //     }
        //     else
        //     {
        //         bannerAd.HideAd();
        //     }
        // };

        // bannerAd.OnAdLoadFailed += error =>
        // {
        //     IsBannerON = false;
        //     OnBannerUiHide?.Invoke();
        //     Debug.LogWarning("LevelPlay banner failed to load: " + error);
        // };

        // bannerAd.OnAdDisplayed += adInfo =>
        // {
        //     Debug.Log("LevelPlay banner displayed: " + adInfo);
        // };

        // bannerAd.OnAdDisplayFailed += (adInfo, error) =>
        // {
        //     IsBannerON = false;
        //     OnBannerUiHide?.Invoke();
        //     Debug.LogWarning("LevelPlay banner failed to display: " + error);
        // };

        // bannerAd.OnAdClicked += adInfo =>
        // {
        //     Debug.Log("LevelPlay banner clicked: " + adInfo);
        // };

        // bannerAd.OnAdCollapsed += adInfo =>
        // {
        //     IsBannerON = false;
        //     OnBannerUiHide?.Invoke();
        // };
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

        if (!CanLoadAds() || !HasAdUnit(configData.AdSetting.Interstitial, "interstitial"))
            return;

        if (interstitial != null)
        {
            interstitial.DestroyAd();
            interstitial = null;
        }

        if (isInterstitialAdLoading)
            return;

        isInterstitialAdLoading = true;
        Debug.Log("Loading LevelPlay interstitial ad...");

        // Create Interstitial object
        interstitial = new LevelPlayInterstitialAd(configData.AdSetting.Interstitial);

        // Register to Interstitial events
        interstitial.OnAdLoaded += InterstitialOnAdLoadedEvent;
        interstitial.OnAdLoadFailed += InterstitialOnAdLoadFailedEvent;
        interstitial.OnAdDisplayed += InterstitialOnAdDisplayedEvent;
        interstitial.OnAdDisplayFailed += InterstitialOnAdDisplayFailedEvent;
        interstitial.OnAdClicked += InterstitialOnAdClickedEvent;
        interstitial.OnAdClosed += InterstitialOnAdClosedEvent;
        interstitial.OnAdInfoChanged += InterstitialOnAdInfoChangedEvent;
        interstitial.OnAdImpressionDataReady += InterstitialOnAdImpressionDataReadyEvent;

        interstitial.LoadAd();
    }


    void InterstialeHandle(LevelPlayInterstitialAd interstitialAd)
    {
        // interstitialAd.OnAdLoaded += adInfo =>
        // {
        //     // isInterstitialAdLoading = false;
        //     Debug.Log("LevelPlay interstitial loaded: " + adInfo);
        // };

        // interstitialAd.OnAdLoadFailed += error =>
        // {
        //     isInterstitialAdLoading = false;
        //     Debug.LogWarning("LevelPlay interstitial failed to load: " + error);
        // };

        // interstitialAd.OnAdClicked += adInfo =>
        // {
        //     Debug.Log("LevelPlay interstitial clicked: " + adInfo);
        // };

        // interstitialAd.OnAdDisplayed += adInfo =>
        // {
        //     Debug.Log("LevelPlay interstitial displayed: " + adInfo);
        // };

        // interstitialAd.OnAdClosed += adInfo =>
        // {
        //     lastInterstitialTime = DateTime.Now;
        //     Action action = pendingInterstitialAction;
        //     pendingInterstitialAction = null;
        //     action?.Invoke();
        //     Invoke(nameof(LoadInterstitial), 2f);
        // };

        // interstitialAd.OnAdDisplayFailed += (adInfo, error) =>
        // {
        //     Action action = pendingInterstitialAction;
        //     pendingInterstitialAction = null;
        //     action?.Invoke();
        //     Debug.LogWarning("LevelPlay interstitial failed to display: " + error);
        //     Invoke(nameof(LoadInterstitial), 2f);
        // };
    }

    public void ShowInterstitial(Action action = null)
    {
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
            action?.Invoke();

            return;
        }

        if (!CanLoadAds())
        {
            action?.Invoke();
            return;
        }

        if (!HasAdUnit(configData.AdSetting.Interstitial, "interstitial"))
        {
            action?.Invoke();
            return;
        }

        if (interstitial == null)
            LoadInterstitial();

        Debug.Log("Attempting to show LevelPlay interstitial ad...");
        if (interstitial != null && interstitial.IsAdReady())
        {
            Debug.Log("Showing LevelPlay interstitial ad...");
            pendingInterstitialAction = action;
            interstitial.ShowAd();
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
        if (!CanLoadAds() || !HasAdUnit(configData.AdSetting.Rewarded, "rewarded"))
            return;

        if (rewarded != null)
        {
            rewarded.DestroyAd();
            rewarded = null;
        }

        if (isRewardedAdloading)
            return;

        Debug.Log("Loading LevelPlay rewarded ad...");
        isRewardedAdloading = true;
        // rewarded.LoadAd();

        rewarded = new LevelPlayRewardedAd(configData.AdSetting.Rewarded);

        // Register to Rewarded Video events
        rewarded.OnAdLoaded += RewardedVideoOnLoadedEvent;
        rewarded.OnAdLoadFailed += RewardedVideoOnAdLoadFailedEvent;
        rewarded.OnAdDisplayed += RewardedVideoOnAdDisplayedEvent;
        rewarded.OnAdDisplayFailed += RewardedVideoOnAdDisplayedFailedEvent;
        rewarded.OnAdRewarded += RewardedVideoOnAdRewardedEvent;
        rewarded.OnAdClicked += RewardedVideoOnAdClickedEvent;
        rewarded.OnAdClosed += RewardedVideoOnAdClosedEvent;
        rewarded.OnAdInfoChanged += RewardedVideoOnAdInfoChangedEvent;
        rewarded.OnAdImpressionDataReady += RewardedVideoOnAdImpressionDataReadyEvent;

        rewarded.LoadAd();
    }

    void Rewaredhandler(LevelPlayRewardedAd rewardedAd)
    {
        // rewardedAd.OnAdLoaded += adInfo =>
        // {
        //     isRewardedAdloading = false;
        //     Debug.Log("LevelPlay rewarded loaded: " + adInfo);
        // };

        // rewardedAd.OnAdLoadFailed += error =>
        // {
        //     isRewardedAdloading = false;
        //     Debug.LogWarning("LevelPlay rewarded failed to load: " + error);
        // };

        // rewardedAd.OnAdDisplayed += adInfo =>
        // {
        //     rewardedEarned = false;
        //     Debug.Log("LevelPlay rewarded displayed: " + adInfo);
        // };

        // rewardedAd.OnAdRewarded += (adInfo, reward) =>
        // {
        //     if (rewardedEarned)
        //         return;

        //     rewardedEarned = true;
        //     Debug.Log("LevelPlay rewarded earned: " + reward);
        //     StartCoroutine(CallToRewardAction());
        // };

        // rewardedAd.OnAdClosed += adInfo =>
        // {
        //     isRewardedAdloading = false;
        //     lastInterstitialTime = DateTime.Now;

        //     if (!rewardedEarned)
        //     {
        //         OnSuccessReward = null;
        //         LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        //     }

        //     rewardedEarned = false;
        //     Invoke(nameof(LoadRewarded), 2f);
        // };

        // rewardedAd.OnAdDisplayFailed += (adInfo, error) =>
        // {
        //     isRewardedAdloading = false;
        //     rewardedEarned = false;
        //     OnSuccessReward = null;
        //     LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        //     Debug.LogWarning("LevelPlay rewarded failed to display: " + error);
        //     Invoke(nameof(LoadRewarded), 2f);
        // };

        rewardedAd.OnAdClicked += adInfo =>
        {
            Debug.Log("LevelPlay rewarded clicked: " + adInfo);
        };

        rewardedAd.OnAdInfoChanged += adInfo =>
        {
            Debug.Log("LevelPlay rewarded info changed: " + adInfo);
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
        rewardedEarned = false;

        if (rewarded == null)
            LoadRewarded();

        if (rewarded != null && rewarded.IsAdReady())
        {
            Debug.Log("Showing LevelPlay rewarded ad...");
            rewarded.ShowAd();
        }
        else
        {
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
            OnSuccessReward = null;
            LoadRewarded();

            Debug.LogWarning("Rewarded Ad is not ready yet.");
            StaticData.MassageAction?.Invoke("Ad is not ready yet");

        }
    }

    #endregion

    #region AppOpen

    void LoadAppOpen()
    {
        LoadInterstitial();
    }

    public void ShowAppOpen()
    {
        if (PlayerPrefs.GetInt("RemoveAds", 0) == 1)
        {
            Debug.Log("Ads are removed, skipping banner load.");
            return;
        }

        ShowAdIfAvailable();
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
        if (CanShowAppOpenAd())
        {
            ShowInterstitial();
        }
        else
        {
            Invoke(nameof(LoadInterstitial), 2f);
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
            Debug.Log("Ads are removed, destroying loaded ads.");

            banner?.DestroyAd();
            interstitial?.DestroyAd();
            rewarded?.DestroyAd();
            banner = null;
            interstitial = null;
            rewarded = null;
            pendingInterstitialAction = null;
            OnSuccessReward = null;
        }
    }

    #endregion

    #region ad callbacks
    // Banner event handlers
    void BannerOnAdLoadedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log("LevelPlay banner loaded: " + adInfo);

        if (ShouldShowBannerInCurrentScene() && IsBannerON)
        {
            banner.ShowAd();
            OnBannerUiShow?.Invoke();
        }
        else
        {
            banner?.HideAd();
        }
        Debug.Log($"[LevelPlaySample] Received BannerOnAdLoadedEvent With AdInfo: {adInfo}");
    }

    void BannerOnAdLoadFailedEvent(LevelPlayAdError error)
    {
        IsBannerON = false;
        OnBannerUiHide?.Invoke();
        Debug.LogWarning($"[LevelPlaySample] Received BannerOnAdLoadFailedEvent With Error: {error}");
    }

    void BannerOnAdClickedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received BannerOnAdClickedEvent With AdInfo: {adInfo}");
    }

    void BannerOnAdDisplayedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received BannerOnAdDisplayedEvent With AdInfo: {adInfo}");
    }

    void BannerOnAdDisplayFailedEvent(LevelPlayAdInfo adInfo, LevelPlayAdError error)
    {

        IsBannerON = false;
        OnBannerUiHide?.Invoke();
        Debug.LogWarning($"[LevelPlaySample] Received BannerOnAdDisplayFailedEvent With AdInfo: {adInfo} and Error: {error}");
    }

    void BannerOnAdCollapsedEvent(LevelPlayAdInfo adInfo)
    {
        IsBannerON = false;
        OnBannerUiHide?.Invoke();
        Debug.Log($"[LevelPlaySample] Received BannerOnAdCollapsedEvent With AdInfo: {adInfo}");
    }

    void BannerOnAdLeftApplicationEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received BannerOnAdLeftApplicationEvent With AdInfo: {adInfo}");
    }

    void BannerOnAdExpandedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received BannerOnAdExpandedEvent With AdInfo: {adInfo}");
    }
    void BannerOnAdImpressionDataReadyEvent(LevelPlayImpressionData impressionData)
    {
        Debug.Log($"[LevelPlaySample] Received BannerOnAdImpressionDataReadyEvent With ImpressionData: {impressionData}");
    }
    // end of banner event handlers

    // Rewarded event handlers

    void RewardedVideoOnLoadedEvent(LevelPlayAdInfo adInfo)
    {
        isRewardedAdloading = false;
        Debug.Log($"[LevelPlaySample] Received RewardedVideoOnLoadedEvent With AdInfo: {adInfo}");
    }
    void RewardedVideoOnAdLoadFailedEvent(LevelPlayAdError error)
    {
        isRewardedAdloading = false;
        Debug.LogWarning($"[LevelPlaySample] Received RewardedVideoOnAdLoadFailedEvent With Error: {error}");
    }

    void RewardedVideoOnAdDisplayedEvent(LevelPlayAdInfo adInfo)
    {
        rewardedEarned = false;

        Debug.Log($"[LevelPlaySample] Received RewardedVideoOnAdDisplayedEvent With AdInfo: {adInfo}");
    }

    void RewardedVideoOnAdDisplayedFailedEvent(LevelPlayAdInfo adInfo, LevelPlayAdError error)
    {
        isRewardedAdloading = false;
        rewardedEarned = false;
        OnSuccessReward = null;
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        Debug.LogWarning("LevelPlay rewarded failed to display: " + error);
        Invoke(nameof(LoadRewarded), 2f);
        Debug.Log($"[LevelPlaySample] Received RewardedVideoOnAdDisplayedFailedEvent With AdInfo: {adInfo} and Error: {error}");
    }

    void RewardedVideoOnAdRewardedEvent(LevelPlayAdInfo adInfo, LevelPlayReward reward)
    {
        if (rewardedEarned)
            return;

        rewardedEarned = true;
        Debug.Log("LevelPlay rewarded earned: " + reward);
        StartCoroutine(CallToRewardAction());
        Debug.Log($"[LevelPlaySample] Received RewardedVideoOnAdRewardedEvent With AdInfo: {adInfo} and Reward: {reward}");
    }

    void RewardedVideoOnAdClickedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received RewardedVideoOnAdClickedEvent With AdInfo: {adInfo}");
    }

    void RewardedVideoOnAdClosedEvent(LevelPlayAdInfo adInfo)
    {
        isRewardedAdloading = false;
        lastInterstitialTime = DateTime.Now;

        if (!rewardedEarned)
        {
            OnSuccessReward = null;
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        }

        rewardedEarned = false;
        Invoke(nameof(LoadRewarded), 2f);
        Debug.Log($"[LevelPlaySample] Received RewardedVideoOnAdClosedEvent With AdInfo: {adInfo}");
    }

    void RewardedVideoOnAdInfoChangedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received RewardedVideoOnAdInfoChangedEvent With AdInfo {adInfo}");
    }
    void RewardedVideoOnAdImpressionDataReadyEvent(LevelPlayImpressionData impressionData)
    {
        Debug.Log($"[LevelPlaySample] Received RewardedVideoOnAdImpressionDataReadyEvent With ImpressionData: {impressionData}");
    }
    // end of rewarded event handlers

    // Interstitial event handlers
    void InterstitialOnAdLoadedEvent(LevelPlayAdInfo adInfo)
    {
        isInterstitialAdLoading = false;
        Debug.Log($"[LevelPlaySample] Received InterstitialOnAdLoadedEvent With AdInfo: {adInfo}");
    }

    void InterstitialOnAdLoadFailedEvent(LevelPlayAdError error)
    {
        isInterstitialAdLoading = false;

        Debug.LogWarning($"[LevelPlaySample] Received InterstitialOnAdLoadFailedEvent With Error: {error}");
    }

    void InterstitialOnAdDisplayedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received InterstitialOnAdDisplayedEvent With AdInfo: {adInfo}");
    }

    void InterstitialOnAdDisplayFailedEvent(LevelPlayAdInfo adInfo, LevelPlayAdError error)
    {
        Action action = pendingInterstitialAction;
        pendingInterstitialAction = null;
        action?.Invoke();
        Debug.LogWarning("LevelPlay interstitial failed to display: " + error);
        Invoke(nameof(LoadInterstitial), 2f);
        Debug.Log($"[LevelPlaySample] Received InterstitialOnAdDisplayFailedEvent With AdInfo: {adInfo} and Error: {error}");
    }

    void InterstitialOnAdClickedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received InterstitialOnAdClickedEvent With AdInfo: {adInfo}");
    }

    void InterstitialOnAdClosedEvent(LevelPlayAdInfo adInfo)
    {
        lastInterstitialTime = DateTime.Now;
        Action action = pendingInterstitialAction;
        pendingInterstitialAction = null;
        action?.Invoke();
        Invoke(nameof(LoadInterstitial), 2f);
        Debug.Log($"[LevelPlaySample] Received InterstitialOnAdClosedEvent With AdInfo: {adInfo}");
    }

    void InterstitialOnAdInfoChangedEvent(LevelPlayAdInfo adInfo)
    {
        Debug.Log($"[LevelPlaySample] Received InterstitialOnAdInfoChangedEvent With AdInfo: {adInfo}");
    }
    void InterstitialOnAdImpressionDataReadyEvent(LevelPlayImpressionData impressionData)
    {
        Debug.Log($"[LevelPlaySample] Received InterstitialOnAdImpressionDataReadyEvent With ImpressionData: {impressionData}");
    }
    // end of interstitial event handlers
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
