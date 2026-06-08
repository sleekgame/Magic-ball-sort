using System.Collections;
using Google.Play.Review;
using UnityEngine;

public class InAppReviewManager : MonoBehaviour
{

    public void ShowReview()
    {
        StartCoroutine(RequestReviewFlow());
    }

    private IEnumerator RequestReviewFlow()
    {
        ReviewManager reviewManager = new ReviewManager();

        var requestFlowOperation = reviewManager.RequestReviewFlow();

        yield return requestFlowOperation;

        if (requestFlowOperation.Error != ReviewErrorCode.NoError)
        {
            Debug.Log("Review Request Error: " + requestFlowOperation.Error);
            yield break;
        }

        PlayReviewInfo playReviewInfo = requestFlowOperation.GetResult();

        var launchFlowOperation =
            reviewManager.LaunchReviewFlow(playReviewInfo);

        yield return launchFlowOperation;

        if (launchFlowOperation.Error != ReviewErrorCode.NoError)
        {
            Debug.Log("Review Launch Error: " + launchFlowOperation.Error);
            yield break;
        }

        Debug.Log("Review Flow Completed");
    }

}
