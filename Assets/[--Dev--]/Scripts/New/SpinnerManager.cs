using DG.Tweening;
using MoreMountains.NiceVibrations;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SpinnerManager : MonoBehaviour
{
    public GameObject SpinButton;
    public GameObject AdSpinbutton;

    [Header("Timer")]
    private const string LastAdTimeKey = "LAST_REWARDED_AD_TIME";

    // 10 hours cooldown
    private readonly TimeSpan cooldown = TimeSpan.FromHours(2);

    public TextMeshProUGUI TimerTxt;

    public GameObject SpinnerObj;
    public GameObject rewardScreen;

    public static Action<int> CallSpinnerEndAction;

    private Coroutine timerRoutine;

    [SerializeField] List<RectTransform> m_allRect;
    [SerializeField] Image m_fadeIMG;

    public TMPro.TextMeshProUGUI RewardTxt;
    void OnEnable()
    {
        CallSpinnerEndAction += SpinnerEnd;

        StartTimer();
    }

    void OnDisable()
    {
        CallSpinnerEndAction -= SpinnerEnd;

        if (timerRoutine != null)
            StopCoroutine(timerRoutine);
    }

    void Start()
    {
        Debug.Log("SpinnerManager Initialized == > " + StaticData.IsRemoveSpinnerAds);
    }

    // ================= TIMER =================

    void StartTimer()
    {
        if (timerRoutine != null)
            StopCoroutine(timerRoutine);

        timerRoutine = StartCoroutine(TimerRoutine());
    }

    IEnumerator TimerRoutine()
    {
        while (true)
        {
            UpdateSpinButtons();

            yield return new WaitForSeconds(1f);
        }
    }

    void UpdateSpinButtons()
    {
        if (PlayerPrefs.HasKey(LastAdTimeKey))
        {
            TimeSpan remaining = GetRemainingTime();

            if (remaining.TotalSeconds > 0)
            {
                TimerTxt.text = $"{LocalizationControl.GetLocalizationString("Free Spin in")}: " + remaining.ToString(@"hh\:mm\:ss");

                SpinButton.SetActive(false);
                AdSpinbutton.SetActive(true);
            }
            else
            {
                TimerTxt.text = LocalizationControl.GetLocalizationString("Free Spin Available");

                SpinButton.SetActive(true);
                AdSpinbutton.SetActive(false);
            }
        }
        else
        {
            TimerTxt.text = LocalizationControl.GetLocalizationString("Free Spin Available");

            SpinButton.SetActive(true);
            AdSpinbutton.SetActive(false);
        }
    }

    // ================= SPINNER =================

    void SpinnerEnd(int coin)
    {
        StaticData.IsRemoveSpinnerAds = true;

        string currentTime = DateTime.UtcNow.ToBinary().ToString();
        PlayerPrefs.SetString(LastAdTimeKey, currentTime);
        PlayerPrefs.Save();

        Debug.Log("Ad cooldown started at: " + DateTime.UtcNow);
        string localizedTemplate = LocalizationControl.GetLocalizationString("Congratulations! You have earned");
        string message = string.Format(localizedTemplate, coin);

        RewardTxt.text = message;
        rewardScreen.SetActive(true);

        StartCoroutine(ShowPanelAnimation());

        StartTimer();
    }

    // ================= UI ANIMATION =================

    IEnumerator ShowPanelAnimation()
    {
        ResetUI();

        yield return new WaitForSeconds(.1f);

        m_fadeIMG.DOFade(.96f, 0.3f);

        foreach (RectTransform rect in m_allRect)
        {
            rect.DOScale(1, 0.3f).SetEase(Ease.OutBack);
            yield return new WaitForSeconds(0.15f);
        }
    }

    IEnumerator HidePanelAnimation()
    {
        yield return new WaitForSeconds(.1f);

        m_fadeIMG.DOFade(0f, 0.3f);

        foreach (RectTransform rect in m_allRect)
        {
            rect.DOScale(0, 0.3f).SetEase(Ease.InBack);
            yield return new WaitForSeconds(0.15f);
        }

        rewardScreen.SetActive(false);
    }

    void ResetUI()
    {
        m_fadeIMG.DOFade(0, 0);
        m_allRect.ForEach(x => x.localScale = Vector3.zero);
    }

    public void ClaimReward_Click()
    {
        StaticData.BtnClickSoundAction?.Invoke();

        StartCoroutine(HidePanelAnimation());
    }

    // ================= TIMER FUNCTIONS =================

    public bool IsAdReady()
    {
        if (!PlayerPrefs.HasKey(LastAdTimeKey))
            return true;

        DateTime lastWatchedTime =
            DateTime.FromBinary(Convert.ToInt64(PlayerPrefs.GetString(LastAdTimeKey)));

        TimeSpan timePassed = DateTime.UtcNow - lastWatchedTime;

        return timePassed >= cooldown;
    }

    public TimeSpan GetRemainingTime()
    {
        if (!PlayerPrefs.HasKey(LastAdTimeKey))
            return TimeSpan.Zero;

        DateTime lastWatchedTime =
            DateTime.FromBinary(Convert.ToInt64(PlayerPrefs.GetString(LastAdTimeKey)));

        TimeSpan timePassed = DateTime.UtcNow - lastWatchedTime;

        TimeSpan remaining = cooldown - timePassed;

        return remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
    }

    public void ResetCooldown()
    {
        PlayerPrefs.DeleteKey(LastAdTimeKey);
    }

    // ================= BUTTON =================

    public void AdSpinBtnClick()
    {
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();


        GameStartupManager.Instance.ShowRewarded(() => EarnedReward()); // EarnedReward()});
                                                                        // UnityAdmobFirebaseInitializer.Instance.ShowRewardedAd(EarnedReward);


    }

    void EarnedReward()
    {
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

        WheelController.i.StartSpin();
    }
}