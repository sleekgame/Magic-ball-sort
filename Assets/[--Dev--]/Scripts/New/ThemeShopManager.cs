using System;
using System.Collections;
using MoreMountains.NiceVibrations;
using TMPro;
using UnityEngine;

public class ThemeShopManager : MonoBehaviour
{
    [SerializeField] Buttons ThemeShops;

    [Header("UI References")]

    public TextMeshProUGUI[] ItemPriceTexts;

    public TextMeshProUGUI timerText;
    public GameObject TimerObj;

    [Header("Settings")]
    public string itemID = "Theme_01";
    private double unlockDuration = 10 * 60 * 60; // 10 hours


    private double unlockEndTime;
    private Coroutine timerCoroutine;
    void OnEnable()
    {

        for (int i = 0; i < ThemeShops.ItemPrice.Length; i++)
        {
            if (i != 1)
            {
                ItemPriceTexts[i].text = ThemeShops.ItemPrice[i].ToString();

            }
            else
            {
                ItemPriceTexts[i].text = $"{LocalizationControl.GetLocalizationString("Free")}";
            }
        }

        if (!PlayerPrefs.HasKey("SaveTheme" + 0))
        {
            PlayerPrefs.SetInt("SaveTheme" + 0, 1);
        }
        ManageThemeShopButtons();
        CheckUnlockStatus();
        // Debug.LogError("Theme Shop Manager Enabled");

    }

    void ManageThemeShopButtons()
    {

        Debug.Log("Manage Theme Shop Buttons");
        for (int i = 0; i < ThemeShops.LockButtons.Count; i++)
        {
            if (PlayerPrefs.GetInt("SaveTheme" + i) == 1)
            {


                ThemeShops.LockButtons[i].SetActive(false);
                if (StaticData.CurrantThemeIndex == i)
                {
                    ThemeShops.UnselectedButtons[i].SetActive(false);
                    ThemeShops.USEButtons[i].SetActive(true);
                }
                else
                {
                    ThemeShops.UnselectedButtons[i].SetActive(true);
                    ThemeShops.USEButtons[i].SetActive(false);
                }

            }
            else
            {
                ThemeShops.LockButtons[i].SetActive(true);
                ThemeShops.UnselectedButtons[i].SetActive(false);
                ThemeShops.USEButtons[i].SetActive(false);
            }
        }
    }

    public void ThemePurchaseButtonClick(int i)
    {
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        Debug.Log("Theme Purchase Button Clicked: " + i + " Current Coins: " + StaticData.GameCoin);

        if (PlayerPrefs.GetInt("SaveTheme" + i) == 1)
        {
            if (StaticData.CurrantThemeIndex == i)
            {
                Debug.Log("Theme already in use");
                StaticData.MassageAction?.Invoke("Theme already in use!");
                return;
            }

            StaticData.CurrantThemeIndex = i;
            ManageThemeShopButtons();

            return;
        }

        if (i == 1 && !PlayerPrefs.HasKey("SaveTheme" + 1) && !PlayerPrefs.HasKey(itemID))
        {
            Watch_AdToUnlock();
            return;
        }

        if (ThemeShops.ItemPrice[i] <= StaticData.GameCoin)
        {
            StaticData.CurrantThemeIndex = i;
            PlayerPrefs.SetInt("SaveTheme" + i, 1);
            StaticData.GameCoin -= ThemeShops.ItemPrice[i];

            StaticData.CoinTxtUpdateAction?.Invoke();

        }
        else
        {
            Debug.Log("Not Enough Coins");
            StaticData.MassageAction?.Invoke("Not Enough Coins!");
        }
        ManageThemeShopButtons();
    }

    #region Watch Ad Func

    public void Watch_AdToUnlock()
    {
        Debug.Log("Watch Ad To Unlock");
        AdsManager.Instance.ShowRewarded(() => UnlockFor10Hours()); // UnlockFor10Hours()
        // UnlockFor10Hours();
    }

    void UnlockFor10Hours()
    {
        Debug.Log("Ad Watched, Unlocking for 10 hours");
        unlockEndTime = GetCurrentTime() + unlockDuration;

        PlayerPrefs.SetString(itemID, unlockEndTime.ToString());
        PlayerPrefs.SetInt("SaveTheme" + 1, 1);
        StaticData.CurrantThemeIndex = 1;
        PlayerPrefs.Save();

        StartTimer();
        ManageThemeShopButtons();
    }

    void CheckUnlockStatus()
    {
        if (!PlayerPrefs.HasKey(itemID))
        {
            UpdateUI(false);
            return;
        }
        StartTimer();


    }

    void StartTimer()
    {
        if (timerCoroutine != null)
            StopCoroutine(timerCoroutine);

        unlockEndTime = double.Parse(PlayerPrefs.GetString(itemID));
        timerCoroutine = StartCoroutine(TimerRoutine());
        UpdateUI(true);

    }

    IEnumerator TimerRoutine()
    {
        while (true)
        {
            double remaining = unlockEndTime - GetCurrentTime();

            if (remaining <= 0)
            {
                PlayerPrefs.DeleteKey(itemID);
                Debug.LogError("Deleting Key: " + itemID);
                PlayerPrefs.DeleteKey("SaveTheme" + 1);

                if (StaticData.CurrantThemeIndex == 1)
                    StaticData.CurrantThemeIndex = 0;

                UpdateUI(false);
                ManageThemeShopButtons();

                yield break;
            }

            UpdateTimerUI(remaining);
            yield return new WaitForSeconds(1f); // Count every second

        }

    }

    void UpdateUI(bool unlocked)
    {
        TimerObj.SetActive(unlocked);
        if (!unlocked)
        {
            timerText.text = "";
        }
    }

    void UpdateTimerUI(double remainingSeconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(remainingSeconds);

        int totalHours = time.Hours + (time.Days * 24);

        timerText.text = string.Format("{0:D2}:{1:D2}:{2:D2}",
            totalHours,
            time.Minutes,
            time.Seconds);


    }

    double GetCurrentTime()
    {
        return DateTime.UtcNow.Subtract(DateTime.UnixEpoch).TotalSeconds;
    }


    #endregion
}
