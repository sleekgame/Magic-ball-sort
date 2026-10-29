using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.LevelPlay;

/// <summary>
/// LevelPlay (ironSource) ads. Persistent singleton (lives on the GameBootstrap object).
/// Ad objects are created ONCE and re-loaded (not destroyed/recreated every time) -> less memory + GC.
/// </summary>
public class AdsManager : MonoBehaviour
{
    public static AdsManager Instance { get; private set; }

    public static Action OnBannerUiShow, OnBannerUiHide;
    public static bool IsBannerON;
    public static DateTime lastInterstitialTime = DateTime.MinValue;

    const string RemoveAdsKey = "RemoveAds";
    const string SplashKey = "LastSplashAdDate";

    [Header("Settings")]
    public int appOpenDelaySeconds = 10;
    [SerializeField] string[] bannerScenes = { "Home", "Game" };

    /// <summary>Set true by GameBootstrap after the first scene is loaded.</summary>
    public bool AppOpenEnabled { get; set; }

    public bool IsReady => adsReady;
    public int LevelCountOnAdsStart => setting != null ? setting.LevelCound_On_Ads_Start : 0;

    AdSetting setting;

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

    // ------------------------------------------------------------------ lifecycle
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        adsRemoved = PlayerPrefs.GetInt(RemoveAdsKey, 0) == 1;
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
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------------ init
    public IEnumerator InitRoutine(AdSetting cfg, float timeoutSeconds = 6f)
    {
#if UNITY_ANDROID || UNITY_IOS
        if (adsReady || initStarted || cfg == null) yield break;

        setting = cfg;
        string appKey = !string.IsNullOrEmpty(cfg.AppKey) ? cfg.AppKey : cfg.AppOpen;
        if (string.IsNullOrEmpty(appKey))
        {
            AppLog.W("LevelPlay AppKey missing in remote config.");
            yield break;
        }

        initStarted = true;
        initFailed = false;
        LevelPlay.OnInitSuccess += OnInitSuccess;
        LevelPlay.OnInitFailed += OnInitFailed;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        LevelPlay.ValidateIntegration();
#endif
        LevelPlay.Init(appKey);

        // Wait a limited time only. If it takes longer, the game continues and
        // ads start loading in the background when init finishes.
        float t = 0f;
        while (!adsReady && !initFailed && t < timeoutSeconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!adsReady && !initFailed)
            AppLog.W("LevelPlay init is slow, continuing in background.");
#else
        yield break;
#endif
    }

    void OnInitSuccess(LevelPlayConfiguration config)
    {
        LevelPlay.OnInitSuccess -= OnInitSuccess;
        LevelPlay.OnInitFailed -= OnInitFailed;
        adsReady = true;
        AppLog.I("LevelPlay init success");
        StartCoroutine(StaggeredLoad());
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
        adsReady && setting != null && NetworkUtil.HasInternet;

    bool HasUnit(string id, string type)
    {
        if (!string.IsNullOrEmpty(id)) return true;
        AppLog.W("LevelPlay " + type + " ad unit id missing in remote config.");
        return false;
    }

    static float Backoff(int attempt) => Mathf.Min(60f, 3f * (1 << Mathf.Min(attempt, 5)));

    void ScheduleClearShowingFlag()
    {
        CancelInvoke(nameof(ClearShowingFlag));
        Invoke(nameof(ClearShowingFlag), 1f);
    }

    void ClearShowingFlag() => isShowingFullscreenAd = false;

    private static readonly System.Collections.Concurrent.ConcurrentQueue<Action> mainThreadActions = new System.Collections.Concurrent.ConcurrentQueue<Action>();

    public static void DispatchOnMainThread(Action action)
    {
        if (action == null) return;
        mainThreadActions.Enqueue(action);
    }

    void Update()
    {
        while (mainThreadActions.TryDequeue(out var action))
        {
            action?.Invoke();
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

        if (!AdsEnabled || !HasUnit(setting.Banner, "banner")) return;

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
        var cfg = new LevelPlayBannerAd.Config.Builder();
        cfg.SetSize(LevelPlayAdSize.BANNER);
        cfg.SetPosition(LevelPlayBannerPosition.BottomCenter);
        cfg.SetRespectSafeArea(false);

        banner = new LevelPlayBannerAd(setting.Banner, cfg.Build());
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
        if (banner != null && wantBanner && !adsRemoved && NetworkUtil.HasInternet)
            banner.LoadAd();
    }

    // ------------------------------------------------------------------ interstitial
    void LoadInterstitial()
    {
        if (adsRemoved || !AdsEnabled || !HasUnit(setting.Interstitial, "interstitial")) return;

        if (interstitial == null)
        {
            interstitial = new LevelPlayInterstitialAd(setting.Interstitial);
            interstitial.OnAdLoaded += InterLoaded;
            interstitial.OnAdLoadFailed += InterLoadFailed;
            interstitial.OnAdDisplayFailed += InterDisplayFailed;
            interstitial.OnAdClosed += InterClosed;
        }

        if (isInterstitialLoading || interstitial.IsAdReady()) return;

        isInterstitialLoading = true;
        interstitial.LoadAd();
    }

    void InterLoaded(LevelPlayAdInfo info)
    {
        isInterstitialLoading = false;
        interRetry = 0;
    }

    void InterLoadFailed(LevelPlayAdError error)
    {
        AppLog.W("Interstitial load failed: " + error);
        isInterstitialLoading = false;
        CancelInvoke(nameof(LoadInterstitial));
        Invoke(nameof(LoadInterstitial), Backoff(++interRetry));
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
        Invoke(nameof(LoadInterstitial), 2f);

        action?.Invoke();

        if (wantBanner && ShouldShowBannerInScene(SceneManager.GetActiveScene().name))
        {
            ShowBanner();
        }
    }

    /// <summary>Shows an interstitial if ready, otherwise just runs the action. Action ALWAYS runs.</summary>
    public void ShowInterstitial(Action action = null)
    {
        if (adsRemoved || !AdsEnabled || !HasUnit(setting.Interstitial, "interstitial"))
        {
            action?.Invoke();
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
            action?.Invoke();
        }
    }

    // ------------------------------------------------------------------ rewarded
    void LoadRewarded()
    {
        if (!AdsEnabled || !HasUnit(setting.Rewarded, "rewarded")) return;

        if (rewarded == null)
        {
            rewarded = new LevelPlayRewardedAd(setting.Rewarded);
            rewarded.OnAdLoaded += RewardLoaded;
            rewarded.OnAdLoadFailed += RewardLoadFailed;
            rewarded.OnAdDisplayed += RewardDisplayed;
            rewarded.OnAdDisplayFailed += RewardDisplayFailed;
            rewarded.OnAdRewarded += RewardEarned;
            rewarded.OnAdClosed += RewardClosed;
        }

        if (isRewardedLoading || rewarded.IsAdReady()) return;

        isRewardedLoading = true;
        rewarded.LoadAd();
    }

    void RewardLoaded(LevelPlayAdInfo info)
    {
        isRewardedLoading = false;
        rewardRetry = 0;
    }

    void RewardLoadFailed(LevelPlayAdError error)
    {
        AppLog.W("Rewarded load failed: " + error);
        isRewardedLoading = false;
        CancelInvoke(nameof(LoadRewarded));
        Invoke(nameof(LoadRewarded), Backoff(++rewardRetry));
    }

    void RewardDisplayed(LevelPlayAdInfo info) => rewardedEarned = false;

    void RewardDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
    {
        AppLog.W("Rewarded display failed: " + error);
        rewardedEarned = false;
        onSuccessReward = null;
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

        if (!rewardedEarned)
        {
            onSuccessReward = null;
            LoadingManager.OnLoadingScreenToggle?.Invoke(false);
        }

        rewardedEarned = false;
        ScheduleClearShowingFlag();
        CancelInvoke(nameof(LoadRewarded));
        Invoke(nameof(LoadRewarded), 2f);

        if (wantBanner && ShouldShowBannerInScene(SceneManager.GetActiveScene().name))
        {
            ShowBanner();
        }
    }

    IEnumerator GiveReward()
    {
        yield return new WaitForEndOfFrame();
        yield return new WaitForSecondsRealtime(0.5f);

        var cb = onSuccessReward;
        onSuccessReward = null;
        cb?.Invoke();
        LoadingManager.OnLoadingScreenToggle?.Invoke(false);
    }

    public void ShowRewarded(Action reward)
    {
        if (!NetworkUtil.HasInternet)
        {
            StaticData.MassageAction?.Invoke("No internet connection");
            return;
        }

        if (!AdsEnabled || !HasUnit(setting.Rewarded, "rewarded"))
        {
            StaticData.MassageAction?.Invoke("Ad is not ready yet");
            return;
        }

        if (rewarded != null && rewarded.IsAdReady())
        {
            onSuccessReward = reward;
            rewardedEarned = false;
            isShowingFullscreenAd = true;
            LoadingManager.OnLoadingScreenToggle?.Invoke(true);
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
