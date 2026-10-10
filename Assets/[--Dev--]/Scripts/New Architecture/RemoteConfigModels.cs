using System;

[Serializable]
public class AdSetting
{
    public int LevelCound_On_Ads_Start;
    public string AppKey;
    public string AppOpen;
    public string Banner;
    public string Interstitial;
    public string Rewarded;
    public string Native;
}

[Serializable]
public class RemoteConfigData
{
    public AdSetting AdSetting;
}
