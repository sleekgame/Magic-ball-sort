
using UnityEngine;
using UnityEngine.UI;
using Gameplay;
using MoreMountains.NiceVibrations;
using System.Collections.Generic;
using System.Collections;

public class SleekGamePlayPanel : MonoBehaviour
{
    [SerializeField] private Button Sleek_undoBtn;
    [SerializeField] private TMPro.TextMeshProUGUI Sleek_lvlTxt;

    public GameObject UndoCountBtn;
    public GameObject UndoAdBtn;

    public TMPro.TextMeshProUGUI UndoCountTxt;

    private void Start()
    {
        Sleek_lvlTxt.text = $"{LocalizationControl.GetLocalizationString("Levels")} {SleekLevelManager.Instance.Level.Number}";
        CheckUndoBtn();
    }

    void CheckUndoBtn()
    {


        if (StaticData.UndoCount > 0)
        {
            UndoCountBtn.SetActive(true);
            UndoAdBtn.SetActive(false);
            UndoCountTxt.text = StaticData.UndoCount.ToString();
        }
        else
        {
            UndoCountBtn.SetActive(false);
            UndoAdBtn.SetActive(true);
        }
    }

    public void SleekOnClickUndo()
    {
        if (StaticData.IsSleekVibrationEnabled)
           MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
        StaticData.BtnClickSoundAction?.Invoke();

        if (StaticData.UndoCount > 0)
        {
            StaticData.UndoCount--;
            SleekLevelManager.Instance.SleekOnClickUndo();
        }
        else
        {
            GameStartupManager.Instance.ShowRewarded(() => SleekLevelManager.Instance.SleekOnClickUndo()); //  SleekLevelManager.Instance.SleekOnClickUndo();

            // SleekLevelManager.Instance.SleekOnClickUndo();

            // UnityAdmobFirebaseInitializer.Instance.ShowRewardedAd(() =>
            // {
            //     SleekLevelManager.Instance.SleekOnClickUndo();
            // });
        }

        CheckUndoBtn();
    }

    public void SleekOnClickRestart()
    {
        if (StaticData.IsSleekVibrationEnabled)
           MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

        StaticData.BtnClickSoundAction?.Invoke();

        SleekGameManager.SleekLoadGame(new SleekLoadGameData
        {
            SleekLevel = SleekLevelManager.Instance.Level,
            SleekGameMode = SleekLevelManager.Instance.GameMode,
        });
    }

    public void SleekOnClickSkip()
    {
        if (StaticData.IsSleekVibrationEnabled)
           MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

        StaticData.BtnClickSoundAction?.Invoke();

     
        GameStartupManager.Instance.ShowRewarded(() =>
       {
           StartCoroutine(SkipLevelCorotutin());
       });
       
    }

    IEnumerator SkipLevelCorotutin()
    {
        
        yield return new WaitForEndOfFrame();
        SleekResourceManager.CompleteLevel(SleekLevelManager.Instance.GameMode, SleekLevelManager.Instance.Level.Number);
        UIManager.Instance.Sleek_Load_NextLevel();
    }

    public void SleekOnClickMenu()
    {

        if (StaticData.IsSleekVibrationEnabled)
           MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

           GameStartupManager.Instance.ShowInterstitial(() =>
           {
        StaticData.BtnClickSoundAction?.Invoke();
               SleekGameManager.SleekLoadScene("Home");
           });


        // SleekGameManager.SleekLoadScene("Home");
    }

    private void Update()
    {
        Sleek_undoBtn.interactable = SleekLevelManager.Instance.HaveUndo;
    }
}