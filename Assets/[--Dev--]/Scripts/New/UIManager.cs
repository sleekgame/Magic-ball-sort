using DG.Tweening;
using MoreMountains.NiceVibrations;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MainMenu
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager i;

        [Header("------------ UI Panels ---------")]

        [Space]
        [SerializeField] private ViewManager m_viewManager;
        [SerializeField] View[] m_allViews;


        [Space(20)]

        [SerializeField] List<Panels> AllPanels;
        [Space(20)]

        [SerializeField] TextMeshProUGUI VersionCodetxt;
        [SerializeField] int BuildCode;
        [SerializeField] private TextMeshProUGUI CoinText;

        public TextMeshProUGUI[] CoinTxts;

        public GameObject Spinner;

        [SerializeField] private HorizontalLayoutGroup bottomUIContainer;

        void Awake()
        {
            m_viewManager.Init(m_allViews);
            i = this;
            Debug.Log("Home UI Manager");
            // StartCoroutine(ChangeLanguageCR());
        }

        private void OnEnable()
        {
            StaticData.Click_LevelButton_Action += Click_LevelButton;
            StaticData.CoinTxtUpdateAction += CointxtUpadte;

            Debug.Log("VVV Subscribing to Banner UI Events");
            AdsManager.OnBannerUiShow += RefreshBannerPadding;
            AdsManager.OnBannerUiHide += RefreshBannerPadding;
            if (AdsManager.Instance != null) AdsManager.Instance.ShowBanner();
            RefreshBannerPadding();
            StartCoroutine(RefreshBannerPaddingDelayed());
            CointxtUpadte();
        }

        private const int PaddingWithBanner = -140;
        private const int PaddingWithoutBanner = -70;
        private int m_appliedPadding = int.MinValue;

        private IEnumerator RefreshBannerPaddingDelayed()
        {
            yield return null;
            RefreshBannerPadding();
            yield return new WaitForSeconds(0.2f);
            RefreshBannerPadding();
        }

        // Poll the real banner state so a late load / failure is always reflected, even if no event is raised.
        private void Update()
        {
            RefreshBannerPadding();
        }

        public void RefreshBannerPadding()
        {
            if (bottomUIContainer == null)
            {
                var groups = GetComponentsInChildren<HorizontalLayoutGroup>(true);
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
            Debug.Log($"VVV Bottom UI padding set to {target} (IsBannerON={AdsManager.IsBannerON})");
        }


        private void OnDisable()
        {
            StaticData.CoinTxtUpdateAction -= CointxtUpadte;

            AdsManager.OnBannerUiShow -= RefreshBannerPadding;
            AdsManager.OnBannerUiHide -= RefreshBannerPadding;
        }

        void Start()
        {
            VersionCodetxt.text = "V" + Application.version + "." + BuildCode;
            Debug.Log("SleekOnInit ===> Sleek Resource Manager <=====");
        }

        // IEnumerator ChangeLanguageCR()
        // {
        //     yield return LanguageScreen.LoadSavedLanguageCoroutine();
        //     OnChangeLanguage();
        // }

        public void OnChangeLanguage()
        {
            // ViewManager.GetView<Dashboard>().ChangeLanguage();
            // m_villageView.ChangeLanguage();
            // ViewManager.GetView<SettingScreen>().ChangeLanguage();
        }

        //  ======== Manage Panel and Popup On Off ========
        void EnableSinglePanel(PanelStat _state)
        {
            foreach (Panels item in AllPanels)
                item.Panel.SetActive(false);

            AllPanels.Find(x => x.State == _state).Panel.SetActive(true);
        }

        void EnablePopup(PanelStat _state, bool IsOn)
        {
            AllPanels.Find(x => x.State == _state).Panel.SetActive(IsOn);

        }
        //  ======== Manage Panel and Popup On Off ======== End

        // ======== GameMode ========
        public void GameModeON_OFF(bool IsOn)
        {
            StaticData.BtnClickSoundAction?.Invoke();

            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

            if (IsOn)
                EnablePopup(PanelStat.GameMode, IsOn);

            RunPopupAnimation(m_gameModeTrans, IsOn, () =>
            {
                if (!IsOn)
                    EnablePopup(PanelStat.GameMode, false);
            });
        }
        public void ModeSelection_ButtonClick(int i)
        {
            StaticData.BtnClickSoundAction?.Invoke();
            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.CurrantGameModeCount = i;
            EnableSinglePanel(PanelStat.levelsPanel);

        }
        // ======== GameMode ======== End




        // ======== Setting ========
        public void SettingPopup_ON_OFF(bool IsOn)
        {
            StaticData.BtnClickSoundAction?.Invoke();
            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

            if (IsOn)
                EnablePopup(PanelStat.SettingPopup, true);
            else
                AdClickManager.RegisterClick();


            RunPopupAnimation(m_settingsTrans, IsOn, () =>
            {
                // This runs when the animation is totally finished
                if (!IsOn)
                {
                    EnablePopup(PanelStat.SettingPopup, false);
                }
            });
        }
        // ======== Setting ======== End

        // ======== Spin ========
        public void SpinBtn(bool IsOn)
        {
            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            if (IsOn)
            {
                EnablePopup(PanelStat.SpinPopup, IsOn);
                Spinner.SetActive(IsOn);
                Spinner.transform.localScale = Vector3.zero;
                Spinner.transform.DOScale(.5f, .3f).SetEase(Ease.OutBack);
            }
            else
            {
                AdClickManager.RegisterClick();

                Spinner.transform.DOScale(0, .3f).SetEase(Ease.InBack);
            }

            RunPopupAnimation(m_spinnerTrans, IsOn, () =>
            {
                if (!IsOn)
                {
                    EnablePopup(PanelStat.SpinPopup, false);
                    Spinner.SetActive(IsOn);

                }
            });
        }
        // ======== Spin ======== End

        // ======== Daily Reward ========
        public void DailyRewardBtn(bool IsOn)
        {
            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            if (IsOn)
                EnablePopup(PanelStat.DailyRewardPopup, IsOn);
            else
                AdClickManager.RegisterClick();


            RunPopupAnimation(m_daliyRewardModeTrans, IsOn, () =>
            {
                if (!IsOn)
                    EnablePopup(PanelStat.DailyRewardPopup, false);
            });
        }
        // ======== Daily Reward ======== End

        // ======== Coin Shop ========
        public void AddCoinBtnClick()
        {
            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            EnableSinglePanel(PanelStat.CoinShopPanel);
            AppData.OpenScreen(m_candyScreen);
        }

        public void CoinBack_btnClick()
        {
            AdClickManager.RegisterClick();

            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            EnableSinglePanel(PanelStat.HomePanel);
            AppData.CloseScreen(m_candyScreen);
        }
        // ======== Coin Shop ======== End

        // ======== Shop ========
        public void Shop_ButtonClick()
        {
            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            EnableSinglePanel(PanelStat.ShopPanel);
            //AppData.SwitchScreen(shopScreen, shopScreen);
            AppData.OpenScreen(shopScreen);
        }

        public void ShopBack_btnClick()
        {
            AdClickManager.RegisterClick();

            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            EnableSinglePanel(PanelStat.HomePanel);
            AppData.CloseScreen(shopScreen);
        }
        // ======== Shop ======== End

        // ======== Level panel ========
        public void LevelScreen_BackButton()
        {
            AdClickManager.RegisterClick();

            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            EnableSinglePanel(PanelStat.HomePanel);
        }

        public void Click_LevelButton(Action _action)
        {
            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            _action?.Invoke();
        }

        public void LanguageScreen_ButtonClick()
        {
            if (StaticData.IsSleekVibrationEnabled)
                MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

            Debug.Log("Opening Language Screen");

            // EnableSinglePanel(PanelStat.HomePanel);
            // AppData.OpenScreen(AppData.languageScreen); 
            ViewManager.ShowOverlay<LanguageScreen>();
        }
        // ======== Level panel ======== End

        // ======== Massage ========
        void CointxtUpadte()
        {
            foreach (TextMeshProUGUI item in CoinTxts)
                item.text = StaticData.GameCoin.ToString();
        }

        void RunPopupAnimation(OpenAnimTrans trans, bool isOpening, System.Action onCompleteCallback)
        {
            // Kill any existing animations on these objects to prevent conflicts
            DOTween.timeScale = 1;

            trans.m_popup.DOKill();
            trans.m_bgBack.DOKill();
            foreach (var t in trans.m_openAnimTrans) t.DOKill();

            Sequence seq = DOTween.Sequence();

            // Optional: Ensure animation plays even if game is paused
            seq.SetUpdate(true);

            if (isOpening)
            {
                // === OPENING ===

                // 1. Setup Initial States (Reset to invisible/zero)
                trans.m_popup.localScale = Vector3.zero;
                Color c = trans.m_bgBack.color;
                c.a = 0f;
                trans.m_bgBack.color = c;

                foreach (var item in trans.m_openAnimTrans) item.localScale = Vector3.zero;

                // 2. Fade In Black Background (0.3s)
                seq.Append(trans.m_bgBack.DOFade(0.96f, 0.3f));

                // 3. Pop Up Main Window (Starts slightly before bg fade ends)
                seq.Join(trans.m_popup.DOScale(1f, 0.4f).SetEase(Ease.OutBack));

                // 4. Staggered Buttons (Pop in one by one)
                for (int i = 0; i < trans.m_openAnimTrans.Length; i++)
                {
                    // Insert adds them with a slight delay relative to the start
                    // i * 0.05f creates the "wave" effect
                    seq.Insert(0.2f + (i * 0.05f), trans.m_openAnimTrans[i].DOScale(1, 0.3f).SetEase(Ease.OutBack));
                }
            }
            else
            {
                // === CLOSING ===

                // 1. Close Buttons First (Quickly)
                for (int i = 0; i < trans.m_openAnimTrans.Length; i++)
                {
                    seq.Join(trans.m_openAnimTrans[i].DOScale(0, 0.2f).SetEase(Ease.InBack));
                }

                // 2. Shrink Main Window + Fade Out Background
                seq.Append(trans.m_popup.DOScale(0f, 0.3f).SetEase(Ease.InBack));
                seq.Join(trans.m_bgBack.DOFade(0f, 0.3f));
            }

            // === FINISH ===
            seq.OnComplete(() =>
            {
                if (onCompleteCallback != null) onCompleteCallback.Invoke();
            });
        }

        [SerializeField] OpenAnimTrans m_settingsTrans;
        [SerializeField] OpenAnimTrans m_gameModeTrans;
        [SerializeField] OpenAnimTrans m_daliyRewardModeTrans;
        [SerializeField] OpenAnimTrans m_spinnerTrans;

        [Space]
        public CanvasGroup shopScreen;
        public CanvasGroup m_candyScreen;
    }
}
[System.Serializable]
public struct OpenAnimTrans
{
    public Image m_bgBack;
    public Transform m_popup;
    public Transform[] m_openAnimTrans;
}

public enum PanelStat
{
    HomePanel,
    ShopPanel,
    CoinShopPanel,
    levelsPanel,
    SpinPopup,
    SettingPopup,
    DailyRewardPopup,
    GameMode
}

[System.Serializable]
public class Panels
{
    public string Name;
    public PanelStat State;
    public GameObject Panel;
}
