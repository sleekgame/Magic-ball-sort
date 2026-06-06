using System;
using System.Collections;
using UnityEngine;


public class StaticData
{
    public static Action<Action> Click_LevelButton_Action = delegate { };

    public static Action<Action> FadeEffect = delegate { };

    public static Action<string> LoadSceneAction = delegate { };

    public static Action<string> MassageAction = delegate { };
    public static Action CoinTxtUpdateAction = delegate { };

    public static Action BtnClickSoundAction = delegate { };

    public static Action RemoveAdCallBackAction = delegate { };

 

    public static int LevelCount = 6;
    public static bool IsFirstTimeOpenaAppOpen = false;
    public static int CurrantGameModeCount;

    // ======= Playerprefeb key =======
    private const string GameCoinKey = "GameCoin";
    public const string IsPlayFirstTime = "PlayFirstTime";
    public const string CurrantThemeIndexKey = "CurrantaThemeIndex";
    public const string CurrantTubeIndexKey = "CurrantaTubeIndex";
    public const string IsRemoveAdsKey = "IsRemoveAdsKey";

    public const string IsUndoCountKey = "IsUndoCountKey";

    // ======= Playerprefeb key ======= End



    // ======== Playerprefeb ========
    public static int GameCoin
    {
        set => PlayerPrefs.SetInt(GameCoinKey, value);
        get => PlayerPrefs.GetInt(GameCoinKey);
    }

    public static int FirstPlayed
    {
        set => PlayerPrefs.SetInt(IsPlayFirstTime, value);
        get => PlayerPrefs.GetInt(IsPlayFirstTime);
    }
    public static int CurrantThemeIndex
    {
        set => PlayerPrefs.SetInt(CurrantThemeIndexKey, value);
        get => PlayerPrefs.GetInt(CurrantThemeIndexKey);
    }

    public static int CurrantTubeIndex
    {
        set => PlayerPrefs.SetInt(CurrantTubeIndexKey, value);
        get => PlayerPrefs.GetInt(CurrantTubeIndexKey);
    }

    public static int UndoCount
    {
        set => PlayerPrefs.SetInt(IsUndoCountKey, value);
        get => PlayerPrefs.GetInt(IsUndoCountKey);
    }

    public static bool IsRemoveSpinnerAds
    {
        set => PlayerPrefs.SetInt(IsRemoveAdsKey, value ? 1 : 0);
        get => PlayerPrefs.GetInt(IsRemoveAdsKey) == 1;
    }
    // ======== Playerprefeb ======== End


    // ======== Audio ======= end
    public static bool IsSleekSoundEnabled
    {
        get { return PlayerPrefs.GetInt(nameof(IsSleekSoundEnabled), 1) == 1; }
        set
        {
            if (value == IsSleekSoundEnabled)
            {
                return;
            }

            PlayerPrefs.SetInt(nameof(IsSleekSoundEnabled), value ? 1 : 0);
            Debug.Log("static bool End == > Sound");

        }
    }

    public static bool IsSleekVibrationEnabled
    {
        get { return PlayerPrefs.GetInt(nameof(IsSleekVibrationEnabled), 1) == 1; }
        set
        {
            if (value == IsSleekVibrationEnabled)
            {
                return;
            }

            PlayerPrefs.SetInt(nameof(IsSleekVibrationEnabled), value ? 1 : 0);
            Debug.Log("static bool End == > Vibration");

        }
    }

    public static bool IsSleekMusicEnabled
    {
        get { return PlayerPrefs.GetInt(nameof(IsSleekMusicEnabled), 1) == 1; }
        set
        {
            if (value == IsSleekMusicEnabled)
            {
                return;
            }

            PlayerPrefs.SetInt(nameof(IsSleekMusicEnabled), value ? 1 : 0);
            Debug.Log("static bool End == > Music");
        }
    }



}
