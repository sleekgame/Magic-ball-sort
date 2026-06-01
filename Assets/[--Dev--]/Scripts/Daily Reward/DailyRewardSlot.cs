using UnityEngine;
using UnityEngine.UI;
using TMPro; // Use 'using UnityEngine.UI;' if using Legacy Text

public class DailyRewardSlot : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI dayText;   // Reference to "Day 1" text
    public TextMeshProUGUI amountText; // Reference to "500" text
    public Button backgroundBtn;     // The Blue/Green background box
    public Image m_bgImg;     // The Blue/Green background box
    //public GameObject claimedCheckmark; // Optional: An icon that appears when claimed

    [Header("Colors")]
    public Color defaultColor = new Color(0.2f, 0.6f, 1f); // Blue (Locked/Future)
    public Color claimedColor = new Color(0.5f, 0.5f, 0.5f); // Grey (Past)
    [SerializeField] Sprite m_enblSp, m_dsblSp;

    public GameObject claimedCheckmark; // Optional: An icon that appears when claimed

    public GameObject DisableImage; // Optional: An image that appears when locked

    public void SetData(int dayNumber, int goldAmount)
    {
        dayText.text = $"{LocalizationControl.GetLocalizationString("Day")} {dayNumber}";
        amountText.text = goldAmount.ToString();
    }

    public void SetState(RewardState state)
    {
        Debug.Log($"SetState state : {state} , {dayText.text}");
        switch (state)
        {
            case RewardState.Locked:
                backgroundBtn.interactable = true;
                m_bgImg.sprite = m_dsblSp;
                m_bgImg.color = defaultColor;
                DisableImage.SetActive(false);
                 claimedCheckmark.SetActive(false);
                break;
            case RewardState.Available:
                backgroundBtn.interactable = true;
                m_bgImg.sprite = m_enblSp;
                m_bgImg.color = defaultColor;
                DisableImage.SetActive(false);

                 claimedCheckmark.SetActive(false);
                break;
            case RewardState.Claimed:
                backgroundBtn.interactable = true;
                m_bgImg.sprite = m_dsblSp;
                m_bgImg.color = claimedColor;
                DisableImage.SetActive(true);

                 claimedCheckmark.SetActive(true);
                break;
        }
    }
}

public enum RewardState { Locked, Available, Claimed }