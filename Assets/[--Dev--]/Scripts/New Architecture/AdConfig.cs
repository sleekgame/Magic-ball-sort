using System;

/// <summary>
/// Static ad configuration and IronSource / LevelPlay Ad Unit IDs.
/// </summary>
public static class AdConfig
{
    public const int LevelCountOnAdsStart = 1;

#if UNITY_ANDROID
    public const string AppKey = "291a87bdd";
    public const string Banner = "wi596jl9uhylwzec";
    public const string Interstitial = "66l6ersqybq8di1t";
    public const string Rewarded = "h58zvrvu64ihqcto";
    public const string AppOpen = "66l6ersqybq8di1t";
#elif UNITY_IOS
    public const string AppKey = "";
    public const string Banner = "";
    public const string Interstitial = "";
    public const string Rewarded = "";
    public const string AppOpen = "";
#else
    public const string AppKey = "291a87bdd";
    public const string Banner = "wi596jl9uhylwzec";
    public const string Interstitial = "66l6ersqybq8di1t";
    public const string Rewarded = "h58zvrvu64ihqcto";
    public const string AppOpen = "66l6ersqybq8di1t";
#endif
}

/// <summary>
/// Kept for backward compatibility if any legacy code references AdSetting.
/// </summary>
[Serializable]
public class AdSetting
{
    public int LevelCound_On_Ads_Start = AdConfig.LevelCountOnAdsStart;
    public string AppKey = AdConfig.AppKey;
    public string AppOpen = AdConfig.AppOpen;
    public string Banner = AdConfig.Banner;
    public string Interstitial = AdConfig.Interstitial;
    public string Rewarded = AdConfig.Rewarded;
}

