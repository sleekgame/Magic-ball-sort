using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.LevelPlay;

/// <summary>
/// LevelPlay (ironSource) ads. Persistent singleton (lives on the GameBootstrap object).
/// On-demand loading: Ads load and display directly when triggered, with a loading screen.
/// No background ad pre-loading.
/// </summary>
public class AdsManager : MonoBehaviour
{
    public const string AdRequestFailedMessage = "ad req faild";

    private static AdsManager s_Instance;
    public static AdsManager Instance
    {
        get
        {
            if (s_Instance == null)
            {
                s_Instance = FindFirstObjectByType<AdsManager>();
                if (s_Instance == null)
                {
                    var go = new GameObject("AdsManager");
                    s_Instance = go.AddComponent<AdsManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return s_Instance;
        }
        private set => s_Instance = value;
    }

    public static Action OnBannerUiShow, OnBannerUiHide;
    public static bool IsBannerON;
    public static DateTime lastInterstitialTime = DateTime.MinValue;

    const string RemoveAdsKey = "RemoveAds";
    const string SplashKey = "LastSplashAdDate";

    [Header("Settings")]
    public int appOpenDelaySeconds = 10;
    [SerializeField] string[] bannerScenes = { "Home", "Game" };

    [Header("Static Ad IDs (Defaults from AdConfig)")]
    [SerializeField] string appKey = AdConfig.AppKey;
    [SerializeField] string bannerId = AdConfig.Banner;
    [SerializeField] string interstitialId = AdConfig.Interstitial;
    [SerializeField] string rewardedId = AdConfig.Rewarded;
    [SerializeField] int levelCountOnAdsStart = AdConfig.LevelCountOnAdsStart;

    /// <summary>Set true by GameBootstrap after the first scene is loaded.</summary>
    public bool AppOpenEnabled { get; set; }

    public bool IsReady => adsReady;
    public string AppKey => !string.IsNullOrEmpty(appKey) ? appKey : AdConfig.AppKey;
    public string BannerId => !string.IsNullOrEmpty(bannerId) ? bannerId : AdConfig.Banner;
    public string InterstitialId => !string.IsNullOrEmpty(interstitialId) ? interstitialId : AdConfig.Interstitial;
    public string RewardedId => !string.IsNullOrEmpty(rewardedId) ? rewardedId : AdConfig.Rewarded;
    public int LevelCountOnAdsStart => levelCountOnAdsStart > 0 ? levelCountOnAdsStart : AdConfig.LevelCountOnAdsStart;

    LevelPlayBannerAd banner;
    LevelPlayInterstitialAd interstitial;
    LevelPlayRewardedAd rewarded;

    bool adsRemoved;
    bool initStarted, adsReady, initFailed;
    bool wantBanner, bannerLoaded;
    bool isInterstitialLoading, isRewardedLoading;
    bool interstitialLoadSuccess, interstitialLoadFailed;
    bool rewardedLoadSuccess, rewardedLoadFailed;
    bool rewardedEarned, isShowingFullscreenAd;
    int bannerRetry;

    Action pendingInterstitialAction;
    Action onSuccessReward;
    Coroutine interstitialRoutine;
    Coroutine rewardedRoutine;

    public static float GetBannerHight() =>
        Instance != null && Instance.banner != null ? Instance.banner.GetAdSize().Height : 0f;

    /// <summary>Checks whether LevelPlay SDK has marked itself as initialized.</summary>
    public static bool IsLevelPlaySdkInitialized()
    {
        try
        {
            var prop = typeof(LevelPlay).GetProperty("IsInitialized",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (prop != null)
            {
                var val = prop.GetValue(null);
                if (val is bool b && b) return true;
            }
        }
        catch (Exception e)
        {
            AppLog.W("Failed to check LevelPlay.IsInitialized: " + e.Message);
        }
        return false;
    }

    // ------------------------------------------------------------------ lifecycle
    void Awake()
    {
        if (s_Instance != null && s_Instance != this) { Destroy(this); return; }
        s_Instance = this;
        adsRemoved = PlayerPrefs.GetInt(RemoveAdsKey, 0) == 1;

        if (transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    void OnEnable()
    {
        StaticData.RemoveAdCallBackAction += OnRemoveAdsChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        StaticData.RemoveAdCallBackAction -= OnRemoveAdsChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
    }

    void OnDestroy()
    {
        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;
        if (interstitialRoutine != null) StopCoroutine(interstitialRoutine);
        if (rewardedRoutine != null) StopCoroutine(rewardedRoutine);
        banner?.DestroyAd();
        interstitial?.DestroyAd();
        rewarded?.DestroyAd();
        if (s_Instance == this) s_Instance = null;
    }

    // ------------------------------------------------------------------ init
    public IEnumerator InitRoutine(float timeoutSeconds = 6f)
    {
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
        if (adsReady) yield break;

        // Check if already initialized by LevelPlayAutoInitializer or prior call
        if (IsLevelPlaySdkInitialized())
        {
            AppLog.I("LevelPlay is already initialized.");
            OnInitSuccess(null);
            yield break;
        }

        string key = AppKey;
        if (string.IsNullOrEmpty(key))
        {
            AppLog.W("LevelPlay AppKey is missing.");
            yield break;
        }

        initStarted = true;
        initFailed = false;

        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;
        LevelPlay.OnInitSuccess += OnInitSuccess;
        LevelPlay.OnInitFailed += OnInitFailed;

        try
        {
            LevelPlay.ValidateIntegration();
            LevelPlay.Init(key);
        }
        catch (Exception e)
        {
            AppLog.W("LevelPlay.Init error: " + e.Message);
        }

        // Wait up to timeoutSeconds. Check both event flag (adsReady) and LevelPlay.IsInitialized property.
        float t = 0f;
        while (!adsReady && !initFailed && t < timeoutSeconds)
        {
            if (IsLevelPlaySdkInitialized())
            {
                OnInitSuccess(null);
                break;
            }
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!adsReady && !initFailed)
        {
            AppLog.W("LevelPlay init is slow, continuing in background.");
            initStarted = false; // allow retry
        }
#else
        yield break;
#endif
    }

    // Overload for backward compatibility
    public IEnumerator InitRoutine(AdSetting cfg, float timeoutSeconds = 6f)
    {
        if (cfg != null)
        {
            if (!string.IsNullOrEmpty(cfg.AppKey)) appKey = cfg.AppKey;
            if (!string.IsNullOrEmpty(cfg.Banner)) bannerId = cfg.Banner;
            if (!string.IsNullOrEmpty(cfg.Interstitial)) interstitialId = cfg.Interstitial;
            if (!string.IsNullOrEmpty(cfg.Rewarded)) rewardedId = cfg.Rewarded;
            if (cfg.LevelCound_On_Ads_Start > 0) levelCountOnAdsStart = cfg.LevelCound_On_Ads_Start;
        }
        return InitRoutine(timeoutSeconds);
    }

    void OnInitSuccess(LevelPlayConfiguration config)
    {
        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;

        if (adsReady) return; // Already handled
        adsReady = true;
        initStarted = false;
        initFailed = false;
        AppLog.I("LevelPlay init success (on-demand loading enabled)");

        // Apply banner if current scene requires it. Interstitial/Rewarded are loaded on-demand.
        DispatchOnMainThread(() => ApplyBannerForScene());
    }

    void OnInitFailed(LevelPlayInitError error)
    {
        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;
        initFailed = true;
        initStarted = false; // allows a retry later
        AppLog.W("LevelPlay init failed: " + error);
    }

    // ------------------------------------------------------------------ helpers
    bool AdsEnabled =>
        adsReady && NetworkUtil.HasInternet;

    bool HasUnit(string id, string type)
    {
        if (!string.IsNullOrEmpty(id)) return true;
        AppLog.W("LevelPlay " + type + " ad unit id is missing.");
        return false;
    }

    static float Backoff(int attempt) => Mathf.Min(60f, 3f * (1 << Mathf.Min(attempt, 5)));

    void ScheduleClearShowingFlag()
    {
        CancelInvoke(nameof(ClearShowingFlag));
        Invoke(nameof(ClearShowingFlag), 1f);
    }

    void ClearShowingFlag() => isShowingFullscreenAd = false;

    private static readonly ConcurrentQueue<Action> mainThreadActions = new ConcurrentQueue<Action>();

    public static void DispatchOnMainThread(Action action)
    {
        if (action == null) return;
        mainThreadActions.Enqueue(action);
    }

    void Update()
    {
        while (mainThreadActions.TryDequeue(out var action))
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception e)
            {
                AppLog.E("MainThreadAction exception: " + e);
            }
        }

        // Failsafe: if LevelPlay SDK became initialized in background
        if (!adsReady && IsLevelPlaySdkInitialized())
        {
            OnInitSuccess(null);
        }
    }

    public static void TriggerBannerUiShow()
    {
        IsBannerON = true;
        DispatchOnMainThread(() =>
        {
            OnBannerUiShow?.Invoke();
            GameBootstrap.OnBannerUiShow?.Invoke();
        });
    }

    public static void TriggerBannerUiHide()
    {
        IsBannerON = false;
        DispatchOnMainThread(() =>
        {
            OnBannerUiHide?.Invoke();
            GameBootstrap.OnBannerUiHide?.Invoke();
        });
    }

    public bool ShouldShowBannerInScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) sceneName = SceneManager.GetActiveScene().name;
        if (bannerScenes != null && Array.IndexOf(bannerScenes, sceneName) >= 0) return true;
        return sceneName == "Home" || sceneName == "Game";
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (adsReady) ApplyBannerForScene(scene.name);
    }

    public void ApplyBannerForScene(string sceneName = null)
    {
        string targetScene = !string.IsNullOrEmpty(sceneName) ? sceneName : SceneManager.GetActiveScene().name;
        if (ShouldShowBannerInScene(targetScene)) ShowBanner();
        else HideBanner();
    }

    // ------------------------------------------------------------------ banner
    public void ShowBanner()
    {
        if (adsRemoved) return;
        wantBanner = true;

        if (!AdsEnabled)
        {
            if (IsLevelPlaySdkInitialized()) OnInitSuccess(null);
            return;
        }

        if (!HasUnit(BannerId, "banner")) return;

        if (banner == null) { CreateBanner(); return; }

        if (bannerLoaded)
        {
            if (!IsBannerON)
            {
                banner.ShowAd();
            }
            TriggerBannerUiShow();
        }
        else
        {
            banner.LoadAd();
        }
    }

    public void HideBanner()
    {
        wantBanner = false;
        banner?.HideAd();
        TriggerBannerUiHide();
    }

    void CreateBanner()
    {
        if (banner != null) return;

        var cfg = new LevelPlayBannerAd.Config.Builder();
        cfg.SetSize(LevelPlayAdSize.BANNER);
        cfg.SetPosition(LevelPlayBannerPosition.BottomCenter);
        cfg.SetRespectSafeArea(false);

        banner = new LevelPlayBannerAd(BannerId, cfg.Build());
        banner.OnAdLoaded += BannerLoaded;
        banner.OnAdDisplayed += BannerDisplayed;
        banner.OnAdLoadFailed += BannerLoadFailed;
        banner.OnAdDisplayFailed += BannerDisplayFailed;
        banner.LoadAd();
    }

    void BannerLoaded(LevelPlayAdInfo info)
    {
        bannerLoaded = true;
        bannerRetry = 0;

        if (wantBanner && !adsRemoved)
        {
            if (!IsBannerON)
            {
                banner.ShowAd();
                TriggerBannerUiShow();
            }
        }
        else
        {
            banner.HideAd();
        }
    }

    void BannerDisplayed(LevelPlayAdInfo info)
    {
        bannerLoaded = true;
        if (wantBanner && !adsRemoved)
        {
            if (!IsBannerON)
            {
                TriggerBannerUiShow();
            }
        }
    }

    void BannerLoadFailed(LevelPlayAdError error)
    {
        AppLog.W("Banner load failed: " + error);
        bannerLoaded = false;

        if (!IsBannerON)
        {
            TriggerBannerUiHide();
        }

        CancelInvoke(nameof(RetryBanner));
        Invoke(nameof(RetryBanner), Backoff(++bannerRetry));
    }

    void BannerDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
    {
        AppLog.W("Banner display failed: " + error);
        TriggerBannerUiHide();
    }

    void RetryBanner()
    {
        if (!wantBanner || adsRemoved || !NetworkUtil.HasInternet) return;
        if (banner == null) CreateBanner();
        else banner.LoadAd();
    }

    // ------------------------------------------------------------------ interstitial
    public bool IsInterstitialReady() => AdsEnabled && interstitial != null && interstitial.IsAdReady();

    void CreateInterstitial()
    {
        if (interstitial != null) return;

        interstitial = new LevelPlayInterstitialAd(InterstitialId);
        interstitial.OnAdLoaded += InterLoaded;
        interstitial.OnAdLoadFailed += InterLoadFailed;
        interstitial.OnAdDisplayed += InterDisplayed;
        interstitial.OnAdDisplayFailed += InterDisplayFailed;
        interstitial.OnAdClosed += InterClosed;
    }

    void InterLoaded(LevelPlayAdInfo info)
    {
        DispatchOnMainThread(() =>
        {
            AppLog.I("Interstitial loaded successfully");
            interstitialLoadSuccess = true;
            interstitialLoadFailed = false;
            isInterstitialLoading = false;
        });
    }

    void InterLoadFailed(LevelPlayAdError error)
    {
        DispatchOnMainThread(() =>
        {
            AppLog.W("Interstitial load failed: " + error);
            interstitialLoadFailed = true;
            interstitialLoadSuccess = false;
            isInterstitialLoading = false;
        });
    }

    void InterDisplayed(LevelPlayAdInfo info)
    {
        DispatchOnMainThread(() =>
        {
            isShowingFullscreenAd = true;
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        });
    }

    void InterDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
    {
        DispatchOnMainThread(() =>
        {
            AppLog.W("Interstitial display failed: " + error);
            StaticData.MassageAction?.Invoke(AdRequestFailedMessage);
            FinishInterstitial();
        });
    }

    void InterClosed(LevelPlayAdInfo info)
    {
        DispatchOnMainThread(() =>
        {
            lastInterstitialTime = DateTime.Now;
            FinishInterstitial();
        });
    }

    void FinishInterstitial()
    {
        ScheduleClearShowingFlag();
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        var action = pendingInterstitialAction;
        pendingInterstitialAction = null;
        interstitialRoutine = null;

        try
        {
            action?.Invoke();
        }
        catch (Exception e)
        {
            AppLog.E("Interstitial callback error: " + e);
        }

        if (wantBanner && ShouldShowBannerInScene(SceneManager.GetActiveScene().name))
        {
            ShowBanner();
        }
    }

    /// <summary>
    /// Loads the interstitial on demand with a loading screen and shows it once loaded.
    /// If loading fails, shows "ad req faild" message and continues the game.
    /// </summary>
    public void ShowInterstitial(Action action = null)
    {
        if (adsRemoved)
        {
            try { action?.Invoke(); } catch (Exception e) { AppLog.E("Interstitial action error: " + e); }
            return;
        }

        if (isShowingFullscreenAd || isInterstitialLoading || isRewardedLoading)
        {
            AppLog.W("An ad is already active or loading.");
            try { action?.Invoke(); } catch (Exception e) { AppLog.E("Interstitial action error: " + e); }
            return;
        }

        if (!NetworkUtil.HasInternet || !HasUnit(InterstitialId, "interstitial"))
        {
            StaticData.MassageAction?.Invoke(AdRequestFailedMessage);
            try { action?.Invoke(); } catch (Exception e) { AppLog.E("Interstitial action error: " + e); }
            return;
        }

        if (interstitialRoutine != null)
        {
            StopCoroutine(interstitialRoutine);
        }
        interstitialRoutine = StartCoroutine(ShowInterstitialRoutine(action));
    }

    IEnumerator ShowInterstitialRoutine(Action action)
    {
        pendingInterstitialAction = action;

        if (!adsReady && IsLevelPlaySdkInitialized())
        {
            adsReady = true;
        }

        if (interstitial == null)
        {
            CreateInterstitial();
        }

        // Show loading screen while ad is loading
        LoadingManager.OnLoadingScreenToggle?.Invoke(true);

        // If ad is already ready, show immediately
        if (interstitial != null && interstitial.IsAdReady())
        {
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
            isShowingFullscreenAd = true;
            interstitial.ShowAd();
            interstitialRoutine = null;
            yield break;
        }

        isInterstitialLoading = true;
        interstitialLoadSuccess = false;
        interstitialLoadFailed = false;

        interstitial.LoadAd();

        float timer = 0f;
        const float timeout = 12f;

        while (!interstitialLoadSuccess && !interstitialLoadFailed && timer < timeout)
        {
            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        isInterstitialLoading = false;
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);

        if (interstitialLoadSuccess && interstitial != null && interstitial.IsAdReady())
        {
            isShowingFullscreenAd = true;
            interstitial.ShowAd();
        }
        else
        {
            AppLog.W("Interstitial load failed or timed out.");
            StaticData.MassageAction?.Invoke(AdRequestFailedMessage);
            FinishInterstitial();
        }

        interstitialRoutine = null;
    }

    // ------------------------------------------------------------------ rewarded
    public bool IsRewardedReady() => AdsEnabled && rewarded != null && rewarded.IsAdReady();

    void CreateRewarded()
    {
        if (rewarded != null) return;

        rewarded = new LevelPlayRewardedAd(RewardedId);
        rewarded.OnAdLoaded += RewardLoaded;
        rewarded.OnAdLoadFailed += RewardLoadFailed;
        rewarded.OnAdDisplayed += RewardDisplayed;
        rewarded.OnAdDisplayFailed += RewardDisplayFailed;
        rewarded.OnAdRewarded += RewardEarned;
        rewarded.OnAdClosed += RewardClosed;
    }

    void RewardLoaded(LevelPlayAdInfo info)
    {
        DispatchOnMainThread(() =>
        {
            AppLog.I("Rewarded ad loaded successfully");
            rewardedLoadSuccess = true;
            rewardedLoadFailed = false;
            isRewardedLoading = false;
        });
    }

    void RewardLoadFailed(LevelPlayAdError error)
    {
        DispatchOnMainThread(() =>
        {
            AppLog.W("Rewarded load failed: " + error);
            rewardedLoadFailed = true;
            rewardedLoadSuccess = false;
            isRewardedLoading = false;
        });
    }

    void RewardDisplayed(LevelPlayAdInfo info)
    {
        DispatchOnMainThread(() =>
        {
            rewardedEarned = false;
            isShowingFullscreenAd = true;
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        });
    }

    void RewardDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
    {
        DispatchOnMainThread(() =>
        {
            AppLog.W("Rewarded display failed: " + error);
            rewardedEarned = false;
            onSuccessReward = null;
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
            ScheduleClearShowingFlag();
            StaticData.MassageAction?.Invoke(AdRequestFailedMessage);
        });
    }

    void RewardEarned(LevelPlayAdInfo info, LevelPlayReward reward)
    {
        DispatchOnMainThread(() =>
        {
            if (rewardedEarned) return;
            rewardedEarned = true;
            StartCoroutine(GiveReward());
        });
    }

    void RewardClosed(LevelPlayAdInfo info)
    {
        DispatchOnMainThread(() =>
        {
            lastInterstitialTime = DateTime.Now;
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);

            if (!rewardedEarned)
            {
                onSuccessReward = null;
            }

            rewardedEarned = false;
            ScheduleClearShowingFlag();

            if (wantBanner && ShouldShowBannerInScene(SceneManager.GetActiveScene().name))
            {
                ShowBanner();
            }
        });
    }

    IEnumerator GiveReward()
    {
        yield return new WaitForEndOfFrame();
        yield return new WaitForSecondsRealtime(0.2f);

        var cb = onSuccessReward;
        onSuccessReward = null;
        try
        {
            cb?.Invoke();
        }
        catch (Exception e)
        {
            AppLog.E("Reward callback error: " + e);
        }
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
    }

    /// <summary>
    /// Loads the rewarded ad on demand with a loading screen and shows it once loaded.
    /// If loading fails, shows "ad req faild" message.
    /// </summary>
    public void ShowRewarded(Action reward)
    {
        if (isShowingFullscreenAd || isInterstitialLoading || isRewardedLoading)
        {
            AppLog.W("An ad is already active or loading.");
            return;
        }

        if (!NetworkUtil.HasInternet || !HasUnit(RewardedId, "rewarded"))
        {
            StaticData.MassageAction?.Invoke(AdRequestFailedMessage);
            return;
        }

        if (rewardedRoutine != null)
        {
            StopCoroutine(rewardedRoutine);
        }
        rewardedRoutine = StartCoroutine(ShowRewardedRoutine(reward));
    }

    IEnumerator ShowRewardedRoutine(Action reward)
    {
        onSuccessReward = reward;
        rewardedEarned = false;

        if (!adsReady && IsLevelPlaySdkInitialized())
        {
            adsReady = true;
        }

        if (rewarded == null)
        {
            CreateRewarded();
        }

        // Show loading screen while ad is loading
        LoadingManager.OnLoadingScreenToggle?.Invoke(true);

        // If ad is already ready, show immediately
        if (rewarded != null && rewarded.IsAdReady())
        {
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
            isShowingFullscreenAd = true;
            rewarded.ShowAd();
            rewardedRoutine = null;
            yield break;
        }

        isRewardedLoading = true;
        rewardedLoadSuccess = false;
        rewardedLoadFailed = false;

        rewarded.LoadAd();

        float timer = 0f;
        const float timeout = 12f;

        while (!rewardedLoadSuccess && !rewardedLoadFailed && timer < timeout)
        {
            timer += Time.unscaledDeltaTime;
            yield return null;
        }

        isRewardedLoading = false;
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);

        if (rewardedLoadSuccess && rewarded != null && rewarded.IsAdReady())
        {
            isShowingFullscreenAd = true;
            rewarded.ShowAd();
        }
        else
        {
            AppLog.W("Rewarded load failed or timed out.");
            StaticData.MassageAction?.Invoke(AdRequestFailedMessage);
            onSuccessReward = null;
        }

        rewardedRoutine = null;
    }

    // ------------------------------------------------------------------ app open (shown on resume)
    void OnApplicationPause(bool pause)
    {
        if (pause || !AppOpenEnabled || !adsReady) return;
        CancelInvoke(nameof(TryShowAppOpen));
        Invoke(nameof(TryShowAppOpen), 0.5f);
    }

    void TryShowAppOpen()
    {
        if (adsRemoved || isShowingFullscreenAd || !CanShowAppOpenAd()) return;
        ShowInterstitial();
    }

    public void ShowAppOpen() => TryShowAppOpen();

    public bool CanShowAppOpenAd() =>
        (DateTime.Now - lastInterstitialTime).TotalSeconds >= appOpenDelaySeconds;

    // ------------------------------------------------------------------ daily splash ad
    public void ShowDailySplashAd(Action onComplete = null)
    {
        string last = PlayerPrefs.GetString(SplashKey, "");
        bool shownToday = DateTime.TryParse(last, out DateTime d) && d.Date >= DateTime.Now.Date;

        if (shownToday) { onComplete?.Invoke(); return; }

        ShowInterstitial(() =>
        {
            PlayerPrefs.SetString(SplashKey, DateTime.Now.Date.ToString("yyyy-MM-dd"));
            PlayerPrefs.Save();
            onComplete?.Invoke();
        });
    }

    // ------------------------------------------------------------------ remove ads (IAP)
    void OnRemoveAdsChanged()
    {
        adsRemoved = PlayerPrefs.GetInt(RemoveAdsKey, 0) == 1;
        if (!adsRemoved) return;

        CancelInvoke(nameof(RetryBanner));

        HideBanner();
        banner?.DestroyAd();
        banner = null;
        bannerLoaded = false;

        interstitial?.DestroyAd();
        interstitial = null;
        pendingInterstitialAction = null;
        // Rewarded stays alive: players who removed ads can still watch rewarded ads voluntarily.
    }
}
