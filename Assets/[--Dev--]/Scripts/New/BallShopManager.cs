using System;
using System.Collections;
using System.Collections.Generic;
using MoreMountains.NiceVibrations;
using MainMenu;
using TMPro;
using UnityEngine;

public class BallShopManager : MonoBehaviour
{
    [SerializeField] Buttons ballShops;

    [Header("UI References")]

    public TextMeshProUGUI[] ItemPriceTexts;

    public TextMeshProUGUI timerText;
    public GameObject TimerObj;

    [Header("Settings")]
    public string itemID = "Ball_01";
    private double unlockDuration = 10 * 60 * 60; // 10 hours
    // private double unlockDuration = 20; // 20 second

    private double unlockEndTime;
    private Coroutine timerCoroutine;

    void OnEnable()
    {
        for (int i = 0; i < ballShops.ItemPrice.Length; i++)
        {
            if (i != 1)
            {
                ItemPriceTexts[i].text = ballShops.ItemPrice[i].ToString();
            }
            else
            {
                ItemPriceTexts[i].text = "Free";
            }
        }

        if (PlayerPrefs.GetInt("SaveBall" + 0) != 1)
        {

            PlayerPrefs.SetInt("SaveBall" + 0, 1);
        }



        CheckUnlockStatus();
        ManageBallShopButtons();
    }

    void ManageBallShopButtons()
    {
        Debug.Log("Manage Ball Shop Buttons " + StaticData.CurrantBallIndex);
        for (int i = 0; i < ballShops.LockButtons.Count; i++)
        {
            ballShops.LockButtons[i].SetActive(false);
            ballShops.UnselectedButtons[i].SetActive(false);
            ballShops.USEButtons[i].SetActive(false);
            if (PlayerPrefs.GetInt("SaveBall" + i) == 1)
            {
                ballShops.UnselectedButtons[i].SetActive(true);
                ballShops.LockButtons[i].SetActive(false);
                ballShops.USEButtons[i].SetActive(false);
            }
            else
            {
                ballShops.LockButtons[i].SetActive(true);
                ballShops.UnselectedButtons[i].SetActive(false);
                ballShops.USEButtons[i].SetActive(false);

            }

            if (StaticData.CurrantBallIndex == i)
            {
                ballShops.UnselectedButtons[i].SetActive(false);
                ballShops.LockButtons[i].SetActive(false);
                ballShops.USEButtons[i].SetActive(true);
            }
        }
    }

    public void BallPurchaseButtonClick(int i)
    {
        if (StaticData.IsSleekVibrationEnabled)
           MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        Debug.Log("Ball Purchase Button Clicked: " + i + " Current Coins: " + StaticData.GameCoin);

        if (PlayerPrefs.GetInt("SaveBall" + i) == 1)
        {
            if (StaticData.CurrantBallIndex == i)
            {
                Debug.Log("Ball already in use");
                StaticData.MassageAction?.Invoke("Ball already in use!");
                return;
            }

            StaticData.CurrantBallIndex = i;
            ManageBallShopButtons();
            return;
        }


        if (i == 1 && !PlayerPrefs.HasKey("SaveBall" + 1) && !PlayerPrefs.HasKey(itemID))
        {
            Watch_AdToUnlock();
            return;
        }

        if (ballShops.ItemPrice[i] <= StaticData.GameCoin)
        {
            StaticData.CurrantBallIndex = i;
            PlayerPrefs.SetInt("SaveBall" + i, 1);
            StaticData.GameCoin -= ballShops.ItemPrice[i];
            StaticData.CoinTxtUpdateAction?.Invoke();
        }
        else
        {
            Debug.Log("Not Enough Coins 1");
            StaticData.MassageAction?.Invoke("Not Enough Coins!");
        }
        ManageBallShopButtons();
    }


    #region Rewarded Ad Unlock Logic
    public void Watch_AdToUnlock()
    {
        Debug.Log("Watch Ad To Unlock");
        GameStartupManager.Instance.ShowRewarded(() => UnlockFor10Hours());
    }

    void UnlockFor10Hours()
    {
        Debug.Log("Ad Watched, Unlocking for 10 hours");
        unlockEndTime = GetCurrentTime() + unlockDuration;

        PlayerPrefs.SetString(itemID, unlockEndTime.ToString());
        PlayerPrefs.SetInt("SaveBall" + 1, 1);
        StaticData.CurrantBallIndex = 1;
        PlayerPrefs.Save();

        UpdateUI(true);
        StartTimer();
        ManageBallShopButtons();
    }

    void CheckUnlockStatus()
    {
        Debug.Log("Check Status === > 1");
        if (PlayerPrefs.GetString(itemID) == "")
        {
            Debug.Log("Check Status === > 1");

            UpdateUI(false);
            return;
        }

        StartTimer();
        // unlockEndTime = double.Parse(PlayerPrefs.GetString(itemID));

        // if (GetCurrentTime() < unlockEndTime)
        // {
        //     Debug.Log("Check Status === > 1");

        //     UpdateUI(true);
        //     StartTimer();
        // }
        // else
        // {
        //     Debug.Log("Check Status === > 1");

        //     PlayerPrefs.DeleteKey(itemID);
        //     PlayerPrefs.DeleteKey("SaveBall" + 1);
        //     UpdateUI(false);
        // }
    }

    void StartTimer()
    {
        if (timerCoroutine != null)
            StopCoroutine(timerCoroutine);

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
                PlayerPrefs.DeleteKey("SaveBall" + 1);

                if (StaticData.CurrantBallIndex == 1)
                {
                    Debug.Log("Currant Ball Index == 0");

                    StaticData.CurrantBallIndex = 0;
                }

                UpdateUI(false);
                ManageBallShopButtons();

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
