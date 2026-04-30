using UnityEngine;
using GooglePlayGames;

public class GPGSManager : MonoBehaviour
{
    public static GPGSManager instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        InitializePlayGames();
        SignIn();
    }

    void InitializePlayGames()
    {
     
        PlayGamesPlatform.DebugLogEnabled = true;
        PlayGamesPlatform.Activate();
    }

    public void SignIn()
    {
        if (!Social.localUser.authenticated)
        {
            Social.localUser.Authenticate(success =>
            {
                if (success)
                {
                    Debug.Log("GPGS Login Success");
                    Debug.Log("Player Name: " + Social.localUser.userName);
                    Debug.Log("Player ID: " + Social.localUser.id);
                }
                else
                {
                    Debug.LogError("GPGS Login Failed");
                }
            });
        }
    }

    public bool IsLoggedIn()
    {
        return Social.localUser.authenticated;
    }
}
