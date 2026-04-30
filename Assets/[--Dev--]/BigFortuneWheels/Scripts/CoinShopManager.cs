using System;
using MoreMountains.NiceVibrations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CoinShopManager : MonoBehaviour
{

    public GameObject adButton;
    public TextMeshProUGUI timerText; // Assign timer text

    private const string LastAdTimeKey = "LastAdTime";
    private TimeSpan cooldownTime = TimeSpan.FromHours(12); // 60 seconds cooldown

    private DateTime nextAvailableTime;
    private bool isCooldownActive;


    public CoinAnimationHelper coinAnimationHelper; // Reference to the CoinAnimationHelper script

    public Transform TragetUI; // Assign the target UI transform (e.g., your gold counter icon)

    void Start()
    {
        CheckCooldown();
    }

    void Update()
    {
        if (!isCooldownActive) return;

        TimeSpan remaining = nextAvailableTime - DateTime.Now;

        if (remaining.TotalSeconds <= 0)
        {
            CooldownFinished();
        }
        else
        {
            timerText.text = FormatTime(remaining);
        }
    }

    void CheckCooldown()
    {
        if (PlayerPrefs.HasKey(LastAdTimeKey))
        {
            DateTime lastAdTime = DateTime.Parse(PlayerPrefs.GetString(LastAdTimeKey));
            nextAvailableTime = lastAdTime + cooldownTime;

            if (DateTime.Now < nextAvailableTime)
            {
                StartCooldown();
                return;
            }
        }

        EnableButton();
    }

    public void OnAdButtonClicked()
    {
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

        StaticData.BtnClickSoundAction?.Invoke();

        if (isCooldownActive)
        { Debug.Log("Ad is on cooldown. Please wait."); return; }
        // Simulate ad watching and reward
        // UnityAdmobFirebaseInitializer.Instance.ShowRewardedAd(GetRewardCoins);
        GameStartupManager.Instance.ShowRewarded(() => GetRewardCoins()); // GetRewardCoins()
    }


    void GetRewardCoins()
    {
        Debug.Log("You received 100 coins as a reward!");
        StaticData.GameCoin += 100;
        StaticData.CoinTxtUpdateAction?.Invoke();

        coinAnimationHelper.PlayCoinAnimation(TragetUI.position, 100); // Play animation from the target UI position

        PlayerPrefs.SetString(LastAdTimeKey, DateTime.Now.ToString());
        PlayerPrefs.Save();

        nextAvailableTime = DateTime.Now + cooldownTime;
        StartCooldown();

    }

    void StartCooldown()
    {
        isCooldownActive = true;
        adButton.SetActive(false);
        timerText.gameObject.SetActive(true);
    }

    void CooldownFinished()
    {
        isCooldownActive = false;
        EnableButton();
    }

    void EnableButton()
    {
        adButton.SetActive(true);
        timerText.gameObject.SetActive(false);
    }

    string FormatTime(TimeSpan time)
    {
        return string.Format("{0:D2}:{1:D2}:{2:D2}",
            time.Hours,
            time.Minutes,
            time.Seconds);
    }
}
