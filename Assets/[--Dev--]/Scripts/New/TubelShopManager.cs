using System;
using System.Collections;
using MoreMountains.NiceVibrations;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using System.Collections.Generic;

public class TubelShopManager : MonoBehaviour
{
    [SerializeField] Buttons TubeShops;

    [Header("UI References")]

    public TextMeshProUGUI[] ItemPriceTexts;

    public TextMeshProUGUI timerText;
    public GameObject TimerObj;

    [Header("Settings")]
    public string itemID = "Tube_01";
       private double unlockDuration = 10 * 60 * 60; // 10 hours
    // private double unlockDuration = 20; // 10 hours


    private double unlockEndTime;
    private Coroutine timerCoroutine;

    void OnEnable()
    {

        for (int i = 0; i < TubeShops.ItemPrice.Length; i++)
        {
            if (i != 1)
            {
                ItemPriceTexts[i].text = TubeShops.ItemPrice[i].ToString();

            }
            else
            {
                ItemPriceTexts[i].text = $"{LocalizationControl.GetLocalizationString("Free")}";
            }
        }

        if (!PlayerPrefs.HasKey("SaveTube" + 0))
        {
            PlayerPrefs.SetInt("SaveTube" + 0, 1);
        }
        CheckUnlockStatus();

        ManageTubeShopButtons();
    }

    void ManageTubeShopButtons()
    {

        Debug.Log("Manage Tube Shop Buttons");
        for (int i = 0; i < TubeShops.LockButtons.Count; i++)
        {
            if (PlayerPrefs.GetInt("SaveTube" + i) == 1)
            {
                TubeShops.LockButtons[i].SetActive(false);
                if (StaticData.CurrantTubeIndex == i)
                {
                    TubeShops.UnselectedButtons[i].SetActive(false);
                    TubeShops.USEButtons[i].SetActive(true);
                }
                else
                {
                    TubeShops.UnselectedButtons[i].SetActive(true);
                    TubeShops.USEButtons[i].SetActive(false);
                }
            }
            else
            {
                TubeShops.LockButtons[i].SetActive(true);
                TubeShops.UnselectedButtons[i].SetActive(false);
                TubeShops.USEButtons[i].SetActive(false);
            }
        }
    }

    public void TubePurchaseButtonClick(int i)
    {
        if (StaticData.IsSleekVibrationEnabled)
           MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        Debug.Log("Tube Purchase Button Clicked: " + i + " Current Coins: " + StaticData.GameCoin);

        if (PlayerPrefs.GetInt("SaveTube" + i) == 1)
        {
            if (StaticData.CurrantTubeIndex == i)
            {
                Debug.Log("Tube already in use");
                StaticData.MassageAction?.Invoke("Tube already in use!");
                return;
            }

            StaticData.CurrantTubeIndex = i;
            ManageTubeShopButtons();

            return;
        }

        if (i == 1 && !PlayerPrefs.HasKey("SaveTube" + 1) && !PlayerPrefs.HasKey(itemID))
        {
            Watch_AdToUnlock();
            return;
        }

        if (TubeShops.ItemPrice[i] <= StaticData.GameCoin)
        {
            StaticData.CurrantTubeIndex = i;
            PlayerPrefs.SetInt("SaveTube" + i, 1);
            StaticData.GameCoin -= TubeShops.ItemPrice[i];

            StaticData.CoinTxtUpdateAction?.Invoke();

        }
        else
        {
            Debug.Log("Not Enough Coins");
            StaticData.MassageAction?.Invoke("Not Enough Coins!");
        }
        ManageTubeShopButtons();
    }

    #region Watch Ad Func

    public void Watch_AdToUnlock()
    {
        Debug.Log("Watch Ad To Unlock");
        AdsManager.Instance.ShowRewarded(() => UnlockFor10Hours()); //
        //  UnlockFor10Hours();
    }

    void UnlockFor10Hours()
    {
        Debug.Log("Ad Watched, Unlocking for 10 hours");
        unlockEndTime = GetCurrentTime() + unlockDuration;

        PlayerPrefs.SetString(itemID, unlockEndTime.ToString());
        PlayerPrefs.SetInt("SaveTube" + 1, 1);
        StaticData.CurrantTubeIndex = 1;
        PlayerPrefs.Save();

        UpdateUI(true);
        StartTimer();
        ManageTubeShopButtons();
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
    }

    IEnumerator TimerRoutine()
    {
        while (true)
        {
            double remaining = unlockEndTime - GetCurrentTime();

            if (remaining <= 0)
            {
                PlayerPrefs.DeleteKey(itemID);
                PlayerPrefs.DeleteKey("SaveTube" + 1);

                if (StaticData.CurrantTubeIndex == 1)
                    StaticData.CurrantTubeIndex = 0;

                UpdateUI(false);
                ManageTubeShopButtons();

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

[Serializable]
public class Buttons
{
    public List<GameObject> LockButtons;
    public List<GameObject> UnselectedButtons;
    public List<GameObject> USEButtons;
    public int[] ItemPrice;
}

