using UnityEngine;

public static class AdClickManager
{
    private const int CLICKS_REQUIRED = 8;
    private static int clickCount = 0;

    public static void RegisterClick()
    {
        clickCount++;
        Debug.Log($"Global click count: {clickCount}");

        if (clickCount >= CLICKS_REQUIRED)
        {
            ShowAd();
            clickCount = 0;
        }
    }

    private static void ShowAd()
    {
        Debug.Log("Showing Ad!");
        GameStartupManager.Instance.ShowInterstitial();
    }
}