using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Put this on ONE object in the first (Bootstrap/Splash) scene.
/// It runs every SDK in a safe order, never blocks forever, then loads the Home scene.
/// The object survives scene changes (it also hosts AdsManager).
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    public static GameBootstrap Instance { get; private set; }


    public static Action OnBannerUiShow;
    public static Action OnBannerUiHide;

    [Header("UI")]
    [SerializeField] Slider progressBar;
    [SerializeField] TMP_Text progressText;

    [Header("Scene")]
    [SerializeField] string nextScene = "Home";

    [Header("Settings")]
    [SerializeField] int targetFrameRate = 60;
    [SerializeField] bool testMode;
    [SerializeField] bool enableAnalytics = true;
    [SerializeField] bool enableCrashlytics = true;
    [SerializeField] string fcmTopic = "all";

    [Header("Daily reminder (local notification)")]
    [SerializeField] string reminderTitle = "We miss you!";
    [SerializeField] string reminderBody = "Come back and play.";
    [SerializeField] int reminderHour = 18;

    const string Key = "Ad_Manager_Android_IronSource";

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    IEnumerator Start()
    {
        if (Instance != this) yield break;

        Application.targetFrameRate = targetFrameRate;
        Application.backgroundLoadingPriority = ThreadPriority.High; // faster loading, only during splash
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        SetProgress(5);
        yield return null;

        // 1) Firebase starts first (Crashlytics catches errors from everything below).
        //    Runs in parallel with Localization.
        var firebaseTask = FirebaseService.InitAsync();

        // 2) Localization
        yield return LocalizationService.LoadSavedLanguageCoroutine();
        SetProgress(20);

        yield return NetworkUtil.WaitForTask(firebaseTask);
        if (FirebaseService.IsReady)
            FirebaseService.ConfigureCollection(enableCrashlytics, enableAnalytics);
        SetProgress(30);

        // 3) Google Play in-app update (only if online)
        if (NetworkUtil.HasInternet)
            yield return InAppUpdateService.CheckRoutine();
        SetProgress(40);

        // 4) Remote config (max ~5 sec) then 5) Ads (max ~6 sec)
        yield return LoadRemoteConfigStep();
        SetProgress(60);

        yield return InitAdsStep();
        SetProgress(75);

        // 6) Light SDKs - none of these block
        FacebookService.Init();
        FirebaseService.InitMessaging(fcmTopic);
        yield return NotificationService.InitRoutine();
        SetProgress(80);

        // 7) Load the first scene
        yield return LoadNextScene();

        // After the scene is active
        Application.backgroundLoadingPriority = ThreadPriority.Normal;
        if (AdsManager.Instance != null) AdsManager.Instance.AppOpenEnabled = true;
        PrivateDnsChecker.CheckAndWarn();

        // If the device was offline at start, keep trying quietly in the background.
        if (AdsManager.Instance == null || !AdsManager.Instance.IsReady)
            StartCoroutine(RetryOnlineServices());
    }

    // ------------------------------------------------------------------ steps
    IEnumerator LoadRemoteConfigStep()
    {
        Debug.Log("Loading remote config...");
        if (!NetworkUtil.HasInternet) yield break;

        Debug.Log("Waiting for Firebase...");

        if (!FirebaseService.IsReady)
            yield return NetworkUtil.WaitForTask(FirebaseService.InitAsync());
            Debug.Log("Firebase ready: " + FirebaseService.IsReady);

        if (!FirebaseService.IsReady) yield break;

        Debug.Log("Fetching remote config...");

        var cache = testMode ? TimeSpan.Zero : TimeSpan.FromHours(1);
        yield return NetworkUtil.WaitForTask(
            FirebaseService.FetchRemoteConfigAsync(Key, cache, 5000));

            Debug.Log("Remote config fetched: " + (FirebaseService.AdConfig != null));
    }

    IEnumerator InitAdsStep()
    {
        var cfg = FirebaseService.AdConfig;
        if (!NetworkUtil.HasInternet || cfg == null || cfg.AdSetting == null) yield break;

        var ads = AdsManager.Instance != null
            ? AdsManager.Instance
            : gameObject.AddComponent<AdsManager>();

        yield return ads.InitRoutine(cfg.AdSetting, 6f);
    }

    IEnumerator RetryOnlineServices()
    {
        var wait = new WaitForSecondsRealtime(20f);

        for (int i = 0; i < 15; i++)
        {
            yield return wait;
            if (!NetworkUtil.HasInternet) continue;

            if (FirebaseService.AdConfig == null)
                yield return LoadRemoteConfigStep();

            yield return InitAdsStep();

            if (AdsManager.Instance != null && AdsManager.Instance.IsReady)
            {
                AdsManager.Instance.AppOpenEnabled = true;
                yield break;
            }
        }
    }

    IEnumerator LoadNextScene()
    {
        var op = SceneManager.LoadSceneAsync(nextScene);
        op.allowSceneActivation = false;

        float shown = 80f;
        while (op.progress < 0.9f)
        {
            float target = 80f + (op.progress / 0.9f) * 20f;
            shown = Mathf.MoveTowards(shown, target, 40f * Time.deltaTime);
            SetProgress(shown);
            yield return null;
        }

        SetProgress(100);
        GC.Collect(); // one cleanup while the splash is still visible (no gameplay hitch)
        yield return new WaitForSeconds(0.2f);

        op.allowSceneActivation = true;
        yield return op;
    }

    void SetProgress(float value)
    {
        if (progressBar) progressBar.value = value / 100f;
        if (progressText) progressText.text = Mathf.RoundToInt(value) + "%";
    }

    // Local notification: schedule when leaving the app, clear when coming back.
    void OnApplicationPause(bool pause)
    {
        if (pause) NotificationService.ScheduleDailyReminder(reminderTitle, reminderBody, reminderHour);
        else NotificationService.CancelAll();
    }
}
