using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using MoreMountains.NiceVibrations;


namespace Gameplay
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        public SleekLevelCompletePanel level_Complete_Panel;
        public GameObject Tutorial_Panel;
        public GameObject win_Effect;
        [SerializeField] private TextMeshProUGUI GameScoreRewardText;

        public static int GameRewardCoin { get; set; }

        int[] RandomReward = { 5, 10, 15, 20, 25, 30 };

        [SerializeField] Sprite[] BackgroundSprite;
        [SerializeField] UnityEngine.UI.Image BackGroundimage;

        [Header("Banner UI")]
        [SerializeField] private HorizontalLayoutGroup bottomUIContainer;

        private const int PaddingWithBanner = -140;
        private const int PaddingWithoutBanner = -70;
        private int m_appliedPadding = int.MinValue;

        private void Awake()
        {
            Instance = this;
            Debug.Log("UI Manager + Game Scene");

            BackGroundimage.sprite = BackgroundSprite[StaticData.CurrantThemeIndex];

            if (bottomUIContainer == null)
            {
                var groups = FindObjectsOfType<HorizontalLayoutGroup>(true);
                foreach (var g in groups)
                {
                    if (g.gameObject.name.ToLower().Contains("bottom"))
                    {
                        bottomUIContainer = g;
                        break;
                    }
                }
            }
        }

        private void OnEnable()
        {
            SleekLevelManager.SleekLevelCompleted += Sleek_Level_Manager_OnLevel_Completed;

            AdsManager.OnBannerUiShow += RefreshBannerPadding;
            AdsManager.OnBannerUiHide += RefreshBannerPadding;
            if (AdsManager.Instance != null) AdsManager.Instance.ShowBanner();
            RefreshBannerPadding();
            StartCoroutine(RefreshBannerPaddingDelayed());
        }

        private void OnDisable()
        {
            SleekLevelManager.SleekLevelCompleted -= Sleek_Level_Manager_OnLevel_Completed;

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
            if (bottomUIContainer == null)
            {
                var groups = FindObjectsOfType<HorizontalLayoutGroup>(true);
                foreach (var g in groups)
                {
                    if (g.gameObject.name.ToLower().Contains("bottom"))
                    {
                        bottomUIContainer = g;
                        break;
                    }
                }
                if (bottomUIContainer == null) return;
            }

            int target = AdsManager.IsBannerON ? PaddingWithBanner : PaddingWithoutBanner;
            if (target == m_appliedPadding && bottomUIContainer.padding.top == target) return;

            m_appliedPadding = target;
            bottomUIContainer.padding.top = target;
            LayoutRebuilder.ForceRebuildLayoutImmediate(bottomUIContainer.GetComponent<RectTransform>());
            Debug.Log($"VVV [Game] Bottom UI padding set to {target} (IsBannerON={AdsManager.IsBannerON})");
        }

        private void Sleek_Level_Manager_OnLevel_Completed()
        {

            StartCoroutine(Sleek_Level_Completed_Enumerator());
        }

        private IEnumerator Sleek_Level_Completed_Enumerator()
        {
            // StaticData.WinEffect?.Invoke();
            yield return new WaitForSeconds(1f);


            Firebase.Analytics.FirebaseAnalytics.LogEvent(
Firebase.Analytics.FirebaseAnalytics.EventLevelUp,
new Firebase.Analytics.Parameter[] {

    new Firebase.Analytics.Parameter(
      Firebase.Analytics.FirebaseAnalytics.ParameterLevel, SleekLevelManager.Instance.Level.ToString()),
}
);
            //Coin
            GameRewardCoin = 0;
            GameRewardCoin = RandomReward[UnityEngine.Random.Range(0, RandomReward.Length)];
            GameScoreRewardText.text = GameRewardCoin.ToString();


            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Success, false, true, this);

            //LevelCompalate_LevelText.text = $"Level {SleekLevelManager.Instance.Level.Number}";
            level_Complete_Panel.gameObject.SetActive(true);
            level_Complete_Panel.StartRoulletAnimation();
            // var point = Camera.main.ScreenToWorldPoint(new Vector3(Screen.width / 2f, Screen.height / 2f)).SleekWithZ(0); 
            // Instantiate(win_Effect, point, Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
        }


        public void Sleek_Load_NextLevel()
        {
            var gameMode = SleekLevelManager.Instance.GameMode;
            var levelNo = SleekLevelManager.Instance.Level.Number;
            if (!SleekResourceManager.HasLevel(gameMode, levelNo + 1))
            {
                SleekGameManager.SleekLoadScene("Home");
            }

            SleekGameManager.SleekLoadGame(new SleekLoadGameData
            {
                SleekLevel = SleekResourceManager.GetLevel(gameMode, levelNo + 1),
                SleekGameMode = gameMode
            });
        }
    }
}