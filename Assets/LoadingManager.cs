using Firebase.Messaging;
using UnityEngine;

public class LoadingManager : MonoBehaviour
{
   public static LoadingManager Instance { get; private set; }

   public static System.Action<bool> OnLoadingScreenToggle;

   public GameObject LoadingScreen;

   void OnEnable()
   {
      OnLoadingScreenToggle += OnOffLoadingScreen;
   }

   void OnDisable()
   {
      OnLoadingScreenToggle -= OnOffLoadingScreen;
   }

   void Awake()
   {
      if (Instance != null && Instance != this)
      {
         Destroy(gameObject);
         return;
      }
      Instance = this;
      DontDestroyOnLoad(gameObject);
   }

   void Start()
   {
      Invoke("ReqestNotificationPermission", 3f);
   }

   


void OnOffLoadingScreen(bool isOn)
{
   LoadingScreen.SetActive(isOn);
}


}
