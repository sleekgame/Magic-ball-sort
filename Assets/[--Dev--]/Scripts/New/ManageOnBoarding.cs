using DG.Tweening;
using Firebase.Analytics;
using GoogleMobileAds.Api;
// using MoreMountains.NiceVibrations;
using MoreMountains.NiceVibrations;
using MainMenu;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ManageOnBoarding : MonoBehaviour
{
    [SerializeField] GameObject GameCanvas, OnBoardingCanvas;

    [SerializeField] GameObject[] OnBardingScreen;
    [SerializeField] GameObject[] Marks;

    public GameObject NxtBtn;

    public GameObject PermissionBtn1_On;
    public GameObject PermissionBtn1_Off;

    [Space(10)]

    public GameObject PermissionBtn2_On;
    public GameObject PermissionBtn2_Off;

    [SerializeField] List<Transform> m_screen1_items;
    [SerializeField] List<Transform> m_screen2_items;
    [SerializeField] List<Transform> m_screen3_items;


    [SerializeField] OpenAnimTrans m_screen1Trans;
    [SerializeField] OpenAnimTrans m_screen2Trans;
    [SerializeField] OpenAnimTrans m_screen3Trans;

    private void Awake()
    {
        if (StaticData.FirstPlayed == 1)
        {
            GameCanvas.SetActive(true);
            OnBoardingCanvas.SetActive(false);
            return;
        }
        GameCanvas.SetActive(false);
        OnBoardingCanvas.SetActive(true);

        NxtBtn.SetActive(false);
        foreach (var item in Marks)
            item.SetActive(false);

        NextbtnClick(0);
        PermissionBtn(0);

        PermissionBtn(1);
    }

    public void NextbtnClick(int i)
    {
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

        StaticData.BtnClickSoundAction?.Invoke();

        foreach (var item in OnBardingScreen)
            item.SetActive(false);

        OnBardingScreen[i].SetActive(true);

        OpenAnimTrans targetAnim = m_screen1Trans;

        switch (i)
        {
            case 0: targetAnim = m_screen1Trans; break;
            case 1: targetAnim = m_screen2Trans; break;
            case 2: targetAnim = m_screen3Trans; break;
        }

        // 🔥 IMPORTANT: Reset BEFORE animation runs
        ResetAnimationState(targetAnim);

        StartCoroutine(AnimaCorutine(targetAnim));
    }
    void ResetAnimationState(OpenAnimTrans trans)
    {
        // Kill any running tween
        trans.m_popup.DOKill();
        trans.m_bgBack.DOKill();

        foreach (var t in trans.m_openAnimTrans)
            t.DOKill();

        // Reset to hidden state BEFORE animation
        trans.m_popup.localScale = Vector3.zero;

        Color c = trans.m_bgBack.color;
        c.a = 0f;
        trans.m_bgBack.color = c;

        foreach (var item in trans.m_openAnimTrans)
            item.localScale = Vector3.zero;

        // Force UI rebuild (THIS fixes layout jump issues)
        LayoutRebuilder.ForceRebuildLayoutImmediate(trans.m_popup as RectTransform);
    }

    IEnumerator AnimaCorutine(OpenAnimTrans openAnim)
    {
        yield return null; // wait ONE frame only (important for UI)
        AppData.RunPopupAnimation(openAnim, true, () => { });
    }


    public void OnGameCanvas() // Last Next button
    {
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        if (StaticData.FirstPlayed != 1)
        {
            DOVirtual.DelayedCall(.25f, () =>
            UIManager.i.DailyRewardBtn(true)
                );

            FirebaseAnalytics.LogEvent("Onboarding_Option_Selected",
   new Parameter("Option", selectedOption)
);
        }
        StaticData.FirstPlayed = 1;


        GameCanvas.SetActive(true);
        OnBoardingCanvas.SetActive(false);
    }
    string selectedOption = "";
    public void SelectOption(int i) // Option Func
    {
        if (StaticData.IsSleekVibrationEnabled)
            MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        NxtBtn.SetActive(true);
        foreach (var item in Marks)
            item.SetActive(false);

        switch (i)
        {
            case 0:
                selectedOption = "Puzzle";
                // FirebaseAnalytics.LogEvent("Onboarding_Option_Selected", "Option", "Option1");
                break;
            case 1:
                selectedOption = "Cards";
                break;
            case 2:
                selectedOption = "Build";
                break;
            case 3:
                selectedOption = "Farming";
                break;
        }
        Marks[i].SetActive(true);
    }

    public void PermissionBtn(int i)
    {
        StaticData.BtnClickSoundAction?.Invoke();

        switch (i)
        {
            case 0:
                Debug.Log("ss");

                // AppData.RunPopupAnimation(m_screen2Trans, true, () =>
                // {
                // });
                PermissionBtn1_On.SetActive(!PermissionBtn1_On.activeInHierarchy);
                PermissionBtn1_Off.SetActive(!PermissionBtn1_Off.activeInHierarchy);
                break;
            case 1:
                Debug.Log("ss f");


                PermissionBtn2_On.SetActive(!PermissionBtn2_On.activeInHierarchy);
                PermissionBtn2_Off.SetActive(!PermissionBtn2_Off.activeInHierarchy);

                break;
        }
    }
}
