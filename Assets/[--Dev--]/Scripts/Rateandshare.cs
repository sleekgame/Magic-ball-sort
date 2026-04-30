using System.Collections;
using System.Collections.Generic;
using Firebase.Messaging;
using MoreMountains.NiceVibrations;
using UnityEngine;
//using UnityEngine.iOS;



public class Rateandshare : MonoBehaviour
{

    void OnEnable()
    {
        ReqestNotificationPermission();
    }
    public void RateUsCalled()
    {
        if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

#if PLATFORM_ANDROID
        Application.OpenURL("https://play.google.com/store/apps/details?id=" + Application.identifier);
#else 
        Device.RequestStoreReview();
#endif
    }

     void ReqestNotificationPermission()
    {
        FirebaseMessaging.TokenReceived += OnTokenReceived;
        FirebaseMessaging.MessageReceived += OnMessageReceived;

        FirebaseMessaging.RequestPermissionAsync();

        Debug.Log("Firebase Messaging Ready");
       
    }

void OnTokenReceived(object sender, TokenReceivedEventArgs token)
{
   Debug.Log("Firebase Token: " + token.Token);
}

void OnMessageReceived(object sender, MessageReceivedEventArgs e)
{
   Debug.Log("Notification Received: " + e.Message.Notification.Title);
}


    public void Sharecalled()
    {
        new NativeShare().SetTitle("Magic Ball Sort - Puzzle game");
        new NativeShare().SetSubject("Share It").SetText("Play Magic Ball Sort – The Most Addictive Puzzle Game! ").Share();

    }   

        public void SendFeedback() // Feedback
    {
        if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

        string email = "sleekgamestudio@gmail.com";
        string subject = "Game Feedback";
        string body = "Write your feedback here...";

        string url = "mailto:" + email +
                     "?subject=" + EscapeURL(subject) +
                     "&body=" + EscapeURL(body);

        Application.OpenURL(url);
    }

    string EscapeURL(string text)
    {
        
        return UnityEngine.Networking.UnityWebRequest.EscapeURL(text).Replace("+", "%20");
    }

    public void PrivacyPolicybutton()
    {
        if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

        Application.OpenURL("https://sites.google.com/view/magicballsort-puzzlegame/home");
    }
}
