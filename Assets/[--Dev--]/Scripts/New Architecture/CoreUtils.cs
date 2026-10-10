using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections;
using UnityEngine;

/// <summary>
/// Info logs are stripped from release builds (string building is skipped too),
/// so no log spam / GC allocations in production. Warnings and errors always stay.
/// </summary>
public static class AppLog
{
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void I(string msg) => UnityEngine.Debug.Log(msg);

    public static void W(string msg) => UnityEngine.Debug.LogWarning(msg);
    public static void E(string msg) => UnityEngine.Debug.LogWarning(msg);
}

public static class NetworkUtil
{
    public static bool HasInternet =>
        Application.internetReachability != NetworkReachability.NotReachable;

    /// <summary>Wait for a Task inside a coroutine without allocations.</summary>
    public static IEnumerator WaitForTask(Task task)
    {
        while (!task.IsCompleted) yield return null;
    }
}
