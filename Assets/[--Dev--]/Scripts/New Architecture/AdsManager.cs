using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.LevelPlay;

/// <summary>
/// LevelPlay (ironSource) ads. Persistent singleton (lives on the GameBootstrap object).
/// Ad objects are created ONCE and re-loaded (not destroyed/recreated every time) -> less memory + GC.
/// </summary>
public class AdsManager : MonoBehaviour
{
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
    bool rewardedEarned, isShowingFullscreenAd;
    int bannerRetry, interRetry, rewardRetry;

    Action pendingInterstitialAction;
    Action onSuccessReward;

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
    }

    void OnDestroy()
    {
        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;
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
        AppLog.I("LevelPlay init success - starting ad preloads");

        DispatchOnMainThread(() => StartCoroutine(StaggeredLoad()));
    }

    void OnInitFailed(LevelPlayInitError error)
    {
        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;
        initFailed = true;
        initStarted = false; // allows a retry later
        AppLog.W("LevelPlay init failed: " + error);
    }

    // Loads one ad at a time to avoid CPU/memory spikes right at startup.
    IEnumerator StaggeredLoad()
    {
        var wait = new WaitForSecondsRealtime(0.5f);
        ApplyBannerForScene();
        yield return wait;
        LoadInterstitial();
        yield return wait;
        LoadRewarded();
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
            // Only call ShowAd() if the banner is not already showing.
            // Redundant ShowAd() calls on an already-visible banner trigger native view recreation,
            // which causes position jumping and layout glitches on auto-refresh.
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
            // On auto-refresh, the banner view is already on screen.
            // Do NOT call ShowAd() again or it shifts/recreates the native view.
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

        // If the banner was already visible when an auto-refresh attempt fails,
        // the existing banner is still displayed on screen. Do NOT hide UI padding.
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

    void LoadInterstitial()
    {
        if (adsRemoved || !AdsEnabled || !HasUnit(InterstitialId, "interstitial")) return;

        if (interstitial == null)
        {
            interstitial = new LevelPlayInterstitialAd(InterstitialId);
            interstitial.OnAdLoaded += InterLoaded;
            interstitial.OnAdLoadFailed += InterLoadFailed;
            interstitial.OnAdDisplayed += InterDisplayed;
            interstitial.OnAdDisplayFailed += InterDisplayFailed;
            interstitial.OnAdClosed += InterClosed;
        }

        if (isInterstitialLoading || interstitial.IsAdReady()) return;

        isInterstitialLoading = true;
        CancelInvoke(nameof(ResetInterstitialLoadingState));
        Invoke(nameof(ResetInterstitialLoadingState), 25f);
        interstitial.LoadAd();
    }

    void ResetInterstitialLoadingState()
    {
        isInterstitialLoading = false;
    }

    void InterLoaded(LevelPlayAdInfo info)
    {
        isInterstitialLoading = false;
        CancelInvoke(nameof(ResetInterstitialLoadingState));
        interRetry = 0;
        AppLog.I("Interstitial loaded successfully");
    }

    void InterLoadFailed(LevelPlayAdError error)
    {
        AppLog.W("Interstitial load failed: " + error);
        isInterstitialLoading = false;
        CancelInvoke(nameof(ResetInterstitialLoadingState));
        CancelInvoke(nameof(LoadInterstitial));
        Invoke(nameof(LoadInterstitial), Backoff(++interRetry));
    }

    void InterDisplayed(LevelPlayAdInfo info)
    {
        isShowingFullscreenAd = true;
    }

    void InterDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
    {
        AppLog.W("Interstitial display failed: " + error);
        FinishInterstitial();
    }

    void InterClosed(LevelPlayAdInfo info)
    {
        lastInterstitialTime = DateTime.Now;
        FinishInterstitial();
    }

    void FinishInterstitial()
    {
        ScheduleClearShowingFlag();
        var action = pendingInterstitialAction;
        pendingInterstitialAction = null;

        CancelInvoke(nameof(LoadInterstitial));
        Invoke(nameof(LoadInterstitial), 1.5f);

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

    /// <summary>Shows an interstitial if ready, otherwise just runs the action. Action ALWAYS runs.</summary>
    public void ShowInterstitial(Action action = null)
    {
        if (adsRemoved || !AdsEnabled || !HasUnit(InterstitialId, "interstitial"))
        {
            try { action?.Invoke(); } catch (Exception e) { AppLog.E("Interstitial action error: " + e); }
            return;
        }

        if (interstitial != null && interstitial.IsAdReady())
        {
            pendingInterstitialAction = action;
            isShowingFullscreenAd = true;
            interstitial.ShowAd();
        }
        else
        {
            LoadInterstitial();
            try { action?.Invoke(); } catch (Exception e) { AppLog.E("Interstitial action error: " + e); }
        }
    }

    // ------------------------------------------------------------------ rewarded
    public bool IsRewardedReady() => AdsEnabled && rewarded != null && rewarded.IsAdReady();

    void LoadRewarded()
    {
        if (!AdsEnabled || !HasUnit(RewardedId, "rewarded")) return;

        if (rewarded == null)
        {
            rewarded = new LevelPlayRewardedAd(RewardedId);
            rewarded.OnAdLoaded += RewardLoaded;
            rewarded.OnAdLoadFailed += RewardLoadFailed;
            rewarded.OnAdDisplayed += RewardDisplayed;
            rewarded.OnAdDisplayFailed += RewardDisplayFailed;
            rewarded.OnAdRewarded += RewardEarned;
            rewarded.OnAdClosed += RewardClosed;
        }

        if (isRewardedLoading || rewarded.IsAdReady()) return;

        isRewardedLoading = true;
        CancelInvoke(nameof(ResetRewardedLoadingState));
        Invoke(nameof(ResetRewardedLoadingState), 25f);
        rewarded.LoadAd();
    }

    void ResetRewardedLoadingState()
    {
        isRewardedLoading = false;
    }

    void RewardLoaded(LevelPlayAdInfo info)
    {
        isRewardedLoading = false;
        CancelInvoke(nameof(ResetRewardedLoadingState));
        rewardRetry = 0;
        AppLog.I("Rewarded ad loaded successfully");
    }

    void RewardLoadFailed(LevelPlayAdError error)
    {
        AppLog.W("Rewarded load failed: " + error);
        isRewardedLoading = false;
        CancelInvoke(nameof(ResetRewardedLoadingState));
        CancelInvoke(nameof(LoadRewarded));
        Invoke(nameof(LoadRewarded), Backoff(++rewardRetry));
    }

    void RewardDisplayed(LevelPlayAdInfo info)
    {
        rewardedEarned = false;
        CancelInvoke(nameof(SafetyDismissLoadingScreen));
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
    }

    void RewardDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
    {
        AppLog.W("Rewarded display failed: " + error);
        rewardedEarned = false;
        onSuccessReward = null;
        CancelInvoke(nameof(SafetyDismissLoadingScreen));
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        ScheduleClearShowingFlag();
        CancelInvoke(nameof(LoadRewarded));
        Invoke(nameof(LoadRewarded), 2f);
    }

    void RewardEarned(LevelPlayAdInfo info, LevelPlayReward reward)
    {
        if (rewardedEarned) return;
        rewardedEarned = true;
        StartCoroutine(GiveReward());
    }

    void RewardClosed(LevelPlayAdInfo info)
    {
        lastInterstitialTime = DateTime.Now;
        CancelInvoke(nameof(SafetyDismissLoadingScreen));
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);

        if (!rewardedEarned)
        {
            onSuccessReward = null;
        }

        rewardedEarned = false;
        ScheduleClearShowingFlag();
        CancelInvoke(nameof(LoadRewarded));
        Invoke(nameof(LoadRewarded), 1.5f);

        if (wantBanner && ShouldShowBannerInScene(SceneManager.GetActiveScene().name))
        {
            ShowBanner();
        }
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
        CancelInvoke(nameof(SafetyDismissLoadingScreen));
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
    }

    void SafetyDismissLoadingScreen()
    {
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
    }

    public void ShowRewarded(Action reward)
    {
        if (!NetworkUtil.HasInternet)
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }

        if (!AdsEnabled || !HasUnit(RewardedId, "rewarded"))
        {
            if (IsLevelPlaySdkInitialized())
            {
                OnInitSuccess(null);
            }
            StaticData.MassageAction?.Invoke("Ad is not ready yet");
            LoadRewarded();
            return;
        }

        if (rewarded != null && rewarded.IsAdReady())
        {
            onSuccessReward = reward;
            rewardedEarned = false;
            isShowingFullscreenAd = true;
            LoadingManager.OnLoadingScreenToggle?.Invoke(true);
            CancelInvoke(nameof(SafetyDismissLoadingScreen));
            Invoke(nameof(SafetyDismissLoadingScreen), 4f);
            rewarded.ShowAd();
        }
        else
        {
            LoadRewarded();
            StaticData.MassageAction?.Invoke("Ad is not ready yet");
        }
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
        CancelInvoke(nameof(LoadInterstitial));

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
