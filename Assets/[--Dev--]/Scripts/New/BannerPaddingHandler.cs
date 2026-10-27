using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Universal component that dynamically adjusts UI layout padding based on banner ad visibility
/// across all scenes (Splash, Home, Game). Can be placed on any GameObject with a HorizontalLayoutGroup
/// or have one assigned in the Inspector.
/// </summary>
public class BannerPaddingHandler : MonoBehaviour
{
    [SerializeField] private HorizontalLayoutGroup targetLayoutGroup;
    public int paddingWithBanner = -140;
    public int paddingWithoutBanner = -70;

    private int m_appliedPadding = int.MinValue;

    private void Awake()
    {
        if (targetLayoutGroup == null)
            targetLayoutGroup = GetComponent<HorizontalLayoutGroup>();
    }

    private void OnEnable()
    {
        AdsManager.OnBannerUiShow += RefreshBannerPadding;
        AdsManager.OnBannerUiHide += RefreshBannerPadding;
        if (AdsManager.Instance != null && AdsManager.Instance.ShouldShowBannerInScene(gameObject.scene.name))
        {
            AdsManager.Instance.ShowBanner();
        }
        RefreshBannerPadding();
        StartCoroutine(RefreshBannerPaddingDelayed());
    }

    private void OnDisable()
    {
        AdsManager.OnBannerUiShow -= RefreshBannerPadding;
        AdsManager.OnBannerUiHide -= RefreshBannerPadding;
    }

    private IEnumerator RefreshBannerPaddingDelayed()
    {
        yield return null;
        RefreshBannerPadding();
        yield return new WaitForSeconds(0.2f);
        RefreshBannerPadding();
    }

    private void Update()
    {
        RefreshBannerPadding();
    }

    public void RefreshBannerPadding()
    {
        if (targetLayoutGroup == null)
        {
            targetLayoutGroup = GetComponent<HorizontalLayoutGroup>();
            if (targetLayoutGroup == null) return;
        }

        int target = AdsManager.IsBannerON ? paddingWithBanner : paddingWithoutBanner;
        if (target == m_appliedPadding && targetLayoutGroup.padding.top == target) return;

        m_appliedPadding = target;
        targetLayoutGroup.padding.top = target;
        LayoutRebuilder.ForceRebuildLayoutImmediate(targetLayoutGroup.GetComponent<RectTransform>());
        Debug.Log($"[{gameObject.scene.name}] BannerPaddingHandler applied padding {target} (IsBannerON={AdsManager.IsBannerON})");
    }
}
