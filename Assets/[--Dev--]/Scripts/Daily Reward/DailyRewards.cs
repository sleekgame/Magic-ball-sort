using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using TMPro;
using DG.Tweening;
using MainMenu;
using MoreMountains.NiceVibrations;
public class DailyRewardManager : MonoBehaviour
{
    [Header("Main UI")]
    public GameObject uiPanel;            // The actual UI Panel (Background) to show/hide
    public bool autoOpenIfReady = true;   // Should this open automatically on start?

    [Header("Configuration")]
    public int[] goldAmounts = new int[7];

    [Header("UI References")]
    public DailyRewardSlot[] rewardSlots;
    public Button claimButton;
    public TextMeshProUGUI statusText;


    // Internal State
    private int currentStreak; [SerializeField] CoinAnimationHelper coinAnimationHelper;
    private DateTime lastClaimTime;

    // Data Keys
    private const string STREAK_KEY = "DailyStreak";
    private const string LAST_CLAIM_KEY = "LastClaimDate";

    public static DailyRewardManager instance;

    private void Awake()
    {
        instance = this;
    }

    void Start()
    {
        LoadData();

        UpdateUI_VisualsOnly();

        // 3. Auto-Open Logic
        if (autoOpenIfReady && CanClaimToday() && StaticData.FirstPlayed == 1)
        {
            // OpenRewardWindow();
            DOVirtual.DelayedCall(.25f, () =>
          UIManager.i.DailyRewardBtn(true)
              );
        }
        else
        {
            // If we don't auto-open, ensure panel is hidden
            if (uiPanel) uiPanel.SetActive(false);
            // 6. Show Splash Ad (Only once per day)
            GameStartupManager.Instance.ShowSplashAd();
        }
    }

    // --- PUBLIC: Call this from your "Daily Reward" Menu Button ---
    public void OpenRewardWindow()
    {
        StaticData.BtnClickSoundAction?.Invoke();

        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        if (uiPanel != null)
        {
            uiPanel.SetActive(true);
            StartCoroutine(AnimatePopupEntry());
        }
        UpdateUI_VisualsOnly();
    }

    public void CloseRewardWindow()
    {
        StaticData.BtnClickSoundAction?.Invoke();

        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        if (uiPanel != null) uiPanel.SetActive(false);
    }

    // --- ANIMATIONS ---

    IEnumerator AnimatePopupEntry()
    {
        // Simple "Bounce" entry animation
        uiPanel.transform.localScale = Vector3.zero;
        float duration = 0.5f;
        float timer = 0;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = timer / duration;
            float scale = Mathf.Sin(t * Mathf.PI * (0.2f + 2.5f * t * t * t)) * Mathf.Pow(1f - t, 2.2f) + t * (1f + (1.2f * (1f - t)));
            float spring = 1.0f + Mathf.Sin(t * 10f) * Mathf.Exp(-t * 5f) * 0.3f; // Dampened sine wave

            float easeOutBack = 1 + 2.70158f * Mathf.Pow(t - 1, 3) + 1.70158f * Mathf.Pow(t - 1, 2);

            yield return null;
        }
        uiPanel.transform.localScale = Vector3.one;
    }

    // --- LOGIC ---

    void LoadData()
    {
        currentStreak = PlayerPrefs.GetInt(STREAK_KEY, 0);
        string timeStr = PlayerPrefs.GetString(LAST_CLAIM_KEY, "");

        if (!string.IsNullOrEmpty(timeStr))
        {
            lastClaimTime = DateTime.Parse(timeStr);
            if (DateTime.Now.Date > lastClaimTime.Date.AddDays(1))
            {
                currentStreak = 0; // Streak Reset
            }
        }
    }

    void UpdateUI_VisualsOnly()
    {
        for (int i = 0; i < rewardSlots.Length; i++)
        {
            rewardSlots[i].SetData(i + 1, goldAmounts[i]);

            if (i < currentStreak)
            {
                rewardSlots[i].SetState(RewardState.Claimed);
            }
            else if (i == currentStreak)
            {
                // TODAY
                if (CanClaimToday())
                {
                    rewardSlots[i].backgroundBtn.interactable = true;
                    rewardSlots[i].SetState(RewardState.Available); // Active Green
                    // Optional: Make today's slot pulse
                    // rewardSlots[i].StartPulseAnim(); 
                }
                else
                {
                    rewardSlots[i].backgroundBtn.interactable = false;
                    rewardSlots[i].SetState(RewardState.Available); // Just claimed
                }
            }
            else
            {
                rewardSlots[i].SetState(RewardState.Locked);
            }
        }

        if (CanClaimToday())
        {
            claimButton.interactable = true;
            if (statusText) statusText.text = "Tap To Claim!";
        }
        else
        {
            claimButton.interactable = false;
            if (statusText) statusText.text = "Next Reward: Tomorrow";
        }
    }

    private bool CanClaimToday()
    {
        string lastDate = PlayerPrefs.GetString(LAST_CLAIM_KEY, "");
        if (string.IsNullOrEmpty(lastDate)) return true;
        DateTime last = DateTime.Parse(lastDate);
        return DateTime.Now.Date > last.Date;
    }

    // --- ACTION ---

    public void OnClaimButtonPressed()
    {
        StaticData.BtnClickSoundAction?.Invoke();

        if (!CanClaimToday()) return;
        StartCoroutine(CollectRewardRoutine());
    }

    IEnumerator CollectRewardRoutine()
    {
        claimButton.interactable = false; // Prevent double click

        // 1. Play Sound
        //if (audioSource && claimSound) audioSource.PlayOneShot(claimSound);

        // 2. Play Particles at the current slot position

        // 3. Animate the Slot (Punch effect)
        Transform targetSlot = rewardSlots[currentStreak].transform;
        Vector3 originalScale = targetSlot.localScale;

        float animTime = 0.3f;
        float t = 0;
        while (t < animTime)
        {
            t += Time.deltaTime;
            // Scale up and down
            float scale = 1.0f + Mathf.Sin((t / animTime) * Mathf.PI) * 0.2f;
            targetSlot.localScale = originalScale * scale;
            yield return null;
        }
        targetSlot.localScale = originalScale;

        // 4. Give Logic
        int reward = goldAmounts[currentStreak];
        AddGold(reward);

        // 5. Save Data
        PlayerPrefs.SetString(LAST_CLAIM_KEY, DateTime.Now.ToString());
        currentStreak++;
        if (currentStreak >= 7) currentStreak = 0;
        PlayerPrefs.SetInt(STREAK_KEY, currentStreak);

        // 6. Show Splash Ad (Only once per day)
        GameStartupManager.Instance.ShowSplashAd();

        // ---> 3.5 PLAY COIN ANIMATION HELPER <---
        if (coinAnimationHelper != null)
        {
            // Pass the slot's position and the amount of gold
            coinAnimationHelper.PlayCoinAnimation(targetSlot.position, reward);

            // Optional: Wait for coins to finish flying before updating the UI number
            yield return new WaitForSeconds(1.0f);
        }

        // 7. Refresh UI to show "Claimed" state
        UpdateUI_VisualsOnly();

        yield return new WaitForSeconds(0.5f); // Wait a bit so user sees the checkmark

        // 8. Close Window (Optional - some games keep it open)
        // CloseRewardWindow(); 
    }

    private void AddGold(int amount)
    {
        StaticData.GameCoin += amount;
        StaticData.CoinTxtUpdateAction?.Invoke();
    }



    [ContextMenu("Reset Save Data")]
    public void ResetData()
    {
        PlayerPrefs.DeleteKey(STREAK_KEY);
        PlayerPrefs.DeleteKey(LAST_CLAIM_KEY);
        Debug.Log("Data Reset");
    }
}