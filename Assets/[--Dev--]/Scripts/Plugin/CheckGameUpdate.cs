using Google.Play.AppUpdate;
using UnityEngine;

public class CheckGameUpdate : MonoBehaviour
{
    private AppUpdateManager appUpdateManager;

    void Start()
    {
        appUpdateManager = new AppUpdateManager();
        CheckForUpdate();
    }

    public void CheckForUpdate()
    {
        var appUpdateInfoOperation = appUpdateManager.GetAppUpdateInfo();

        appUpdateInfoOperation.Completed += (operation) =>
        {
            if (operation.Error != AppUpdateErrorCode.NoError)
            {
                Debug.Log("Update check failed: " + operation.Error);
                return;
            }

            var appUpdateInfo = operation.GetResult();

            if (appUpdateInfo.UpdateAvailability == UpdateAvailability.UpdateAvailable)
            {
                StartUpdate(appUpdateInfo);
            }
        };
    }

    private void StartUpdate(AppUpdateInfo info)
    {
        appUpdateManager.StartUpdate(
            info,
            AppUpdateOptions.FlexibleAppUpdateOptions()
        );
    }
}
