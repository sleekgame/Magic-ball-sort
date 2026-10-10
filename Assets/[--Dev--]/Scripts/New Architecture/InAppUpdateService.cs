using System.Collections;
using UnityEngine;

#if UNITY_ANDROID && !UNITY_EDITOR
using Google.Play.AppUpdate;
using Google.Play.Common;
#endif

/// <summary>
/// Google Play immediate in-app update. Run it as a coroutine from the bootstrap.
/// If no update exists it returns in a moment.
/// </summary>
public static class InAppUpdateService
{
    public static IEnumerator CheckRoutine()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        var manager = new AppUpdateManager();
        var infoOp = manager.GetAppUpdateInfo();
        yield return infoOp;

        if (infoOp.Error != AppUpdateErrorCode.NoError)
        {
            AppLog.W("Update check failed: " + infoOp.Error);
            yield break;
        }

        var info = infoOp.GetResult();

        if (info.UpdateAvailability == UpdateAvailability.UpdateAvailable ||
            info.UpdateAvailability == UpdateAvailability.DeveloperTriggeredUpdateInProgress)
        {
            var startOp = manager.StartUpdate(info, AppUpdateOptions.ImmediateAppUpdateOptions());
            yield return startOp; // Play UI takes over; app restarts after update
        }
#else
        yield break;
#endif
    }
}
