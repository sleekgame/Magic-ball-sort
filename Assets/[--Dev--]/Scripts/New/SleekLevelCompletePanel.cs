using DG.Tweening;
using MoreMountains.NiceVibrations;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace Gameplay
{
    public class SleekLevelCompletePanel : MonoBehaviour
    {
        [SerializeField] private TMPro.TextMeshProUGUI Sleek_toastTxt;
        [SerializeField] private List<string> Sleek_toasts = new List<string>();

        // GameObject _Winpartical;
        private Vector3 baseScale;
        public float referenceOrthoSize = 5f; // base orthographic size


        [Header("UI References")]
        [SerializeField] RectTransform m_pointerRect;   // Drag the moving pointer here
        [SerializeField] RectTransform m_barAreaRect;   // Drag the parent bar (container of the x10, x20 images)
        [SerializeField] TextMeshProUGUI m_liveMultiplierTXT; // The text that shows "10x", "20x" etc.

        [Header("Settings")]
        [SerializeField] float m_speed = 300f;          // How fast the pointer moves
        [SerializeField] int[] m_multipliers = { 10, 20, 30, 20, 10 }; // The values from left to right

        private bool m_isSpinning = false;
        private float m_barWidth;
        private float m_leftX;
        [Header("Animation Settings")]
        [SerializeField] private float m_snapDuration = 0.5f; // How long the snap takes
        [SerializeField] private AnimationCurve m_snapCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Controls the "feel"
        [SerializeField] RectTransform[] m_getmultiXpos;

        [SerializeField] List<RectTransform> m_allRect;
        [SerializeField] GameObject m_loadinScreen;

        private void Start()
        {
            // Calculate the boundaries based on the container size
            m_barWidth = m_barAreaRect.rect.width - 150;
            Debug.Log($"Bar Width: {m_barWidth}");
            // Assuming the pivot of the pointer is 0.5 (center) and the bar is center-aligned
            // We calculate the left-most local X position
            m_leftX = -(m_barWidth / 2f);
        }
        private void OnEnable()
        {
            Sleek_toastTxt.text = Sleek_toasts.Sleek_GetRandom();
            Sleek_toastTxt.gameObject.SetActive(true);

            goldTxt.text = StaticData.GameCoin.ToString();
        }
        int m_winGoldReward = 0;

        private void Update()
        {

            if (!m_isSpinning) return;

            // Your existing movement logic
            float pingPongX = Mathf.PingPong(Time.time * m_speed, m_barWidth);
            m_pointerRect.anchoredPosition = new Vector2(m_leftX + pingPongX, m_pointerRect.anchoredPosition.y);

            // Your existing text update logic
            float ratio = pingPongX / m_barWidth;
            int index = Mathf.FloorToInt(ratio * m_multipliers.Length);
            index = Mathf.Clamp(index, 0, m_multipliers.Length - 1);

            // --- NEW: SMOOTH SCALE ANIMATION ---
            float scaleSpeed = 15f; // How fast the blocks pop up and shrink down
            float activeScale = 1.25f; // How big the highlighted block gets

            for (int i = 0; i < m_getmultiXpos.Length; i++)
            {
                if (m_getmultiXpos[i] != null)
                {
                    // If this is the current index, its target size is 'activeScale'. Otherwise, it's 1.
                    float targetScaleValue = (i == index) ? activeScale : 1f;
                    Vector3 targetScale = new Vector3(targetScaleValue, targetScaleValue, targetScaleValue);

                    // Smoothly lerp towards the target scale
                    m_getmultiXpos[i].localScale = Vector3.Lerp(m_getmultiXpos[i].localScale, targetScale, Time.deltaTime * scaleSpeed);
                }
            }
        }

        public void StartRoulletAnimation()
        {
            m_isSpinning = true;
            StartCoroutine(ShowPanelAnimation());
        }


        [Header("UI References")]
        [Tooltip("The Coin UI Image Prefab to spawn")]
        public GameObject coinPrefab;
        [Tooltip("Where the coins start (e.g., the reward button)")]
        public RectTransform spawnPoint;
        [Tooltip("Where the coins go (e.g., the top right coin icon)")]
        public RectTransform targetPoint;
        [Tooltip("The UI Canvas or a Panel to parent the spawned coins to")]
        public RectTransform canvasRect;
        public TextMeshProUGUI goldTxt;

        [Header("Animation Settings")]
        public int coinsToSpawn = 5;
        public float spawnDelay = 0.1f;
        public float moveDuration = 0.1f;
        public float scatterRange = .5f; // Gives a nice little pop effect
        [SerializeField] Image m_fadeIMG;

        public GameObject goldParticle;



        // Call this method from your UI Button OnClick!
        public void StartCoinAnimation()
        {
            StartCoroutine(SpawnCoinsCoroutine());
        }
        private IEnumerator SpawnCoinsCoroutine()
        {
            // 1. Calculate how much gold each flying coin represents
            int amountPerCoin = m_winGoldReward / coinsToSpawn;
            int remainder = m_winGoldReward % coinsToSpawn;

            for (int i = 0; i < coinsToSpawn; i++)
            {
                // Spawn the coin exactly at the start point (not scattered yet)
                GameObject coin = Instantiate(coinPrefab, canvasRect);
                coin.transform.position = spawnPoint.position;

                // Calculate the scatter position
                Vector3 randomOffset = new Vector3(
                    Random.Range(-scatterRange, scatterRange),
                    Random.Range(-scatterRange, scatterRange),
                    0f
                );
                Vector3 scatterPos = spawnPoint.position + randomOffset;

                // 2. Figure out this specific coin's value
                int coinValue = amountPerCoin;
                if (i == coinsToSpawn - 1)
                {
                    coinValue += remainder;
                }

                // 3. Start moving the coin, passing BOTH the scatter position and the target!
                StartCoroutine(MoveCoinCoroutine(coin, scatterPos, targetPoint.position, coinValue));

                // Wait a tiny bit before spawning the next one
                yield return new WaitForSeconds(spawnDelay);
            }

            // 4. Wait for ALL animations to finish before loading the next level!
            // (Scatter duration + pause + move duration) + a little buffer
            yield return new WaitForSeconds(0.3f + 0.1f + moveDuration + (coinsToSpawn * spawnDelay));

            UIManager.Instance.Sleek_Load_NextLevel();
            if (m_loadinScreen != null)
            {
                m_loadinScreen.gameObject.SetActive(false);
            }
        }

        private IEnumerator MoveCoinCoroutine(GameObject coin, Vector3 scatterPos, Vector3 targetPos, int coinValue)
        {
            // --- PHASE 1: SCATTER (POP OUT) ---
            Vector3 startPos = coin.transform.position;
            float scatterDuration = 0.3f; // How fast it pops out
            float elapsedTime = 0f;

            // Optional Juice: Start tiny and scale up using DOTween!
            coin.transform.localScale = Vector3.zero;
            coin.transform.DOScale(Vector3.one, scatterDuration).SetEase(Ease.OutBack);

            while (elapsedTime < scatterDuration)
            {
                elapsedTime += Time.deltaTime;
                // Ease out movement so it snaps into place
                float t = elapsedTime / scatterDuration;
                t = Mathf.Sin(t * Mathf.PI * 0.5f);

                coin.transform.position = Vector3.Lerp(startPos, scatterPos, t);

                yield return null;
            }
            coin.transform.position = scatterPos;

            // Wait a tiny fraction of a second before flying up
            yield return new WaitForSeconds(0.1f);

            // --- PHASE 2: FLY TO TARGET ---
            startPos = coin.transform.position;
            elapsedTime = 0f;

            while (elapsedTime < moveDuration)
            {
                elapsedTime += Time.deltaTime;

                // Smoothstep easing
                float t = elapsedTime / moveDuration;
                t = t * t * (3f - 2f * t);

                coin.transform.position = Vector3.Lerp(startPos, targetPos, t);
                yield return null;
            }

            coin.transform.position = targetPos;
            Destroy(coin);

            if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            // --- PHASE 3: FINISH & UPDATE UI ---
            if (goldParticle != null)
            {
                goldParticle.SetActive(true);
            }

            StaticData.GameCoin += coinValue;

            if (goldTxt != null)
            {
                goldTxt.text = StaticData.GameCoin.ToString();
                goldTxt.transform.DOScale(1.3f, 0.1f).OnComplete(() => goldTxt.transform.DOScale(1f, 0.1f));
            }
        }

        IEnumerator ShowPanelAnimation()
        {
            ResetUI();
            m_fadeIMG.DOFade(.96f, 0.3f);
            yield return new WaitForSeconds(.1f);

            foreach (RectTransform rect in m_allRect)
            {
                rect.DOScale(1, 0.3f).SetEase(Ease.OutBack);
                yield return new WaitForSeconds(0.15f);
            }

            yield return new WaitForSeconds(0.15f);
            //m_canvasGroup.blocksRaycasts = true;
        }
        void ResetUI()
        {
            m_fadeIMG.DOFade(0, 0);
            m_allRect.ForEach(x => x.localScale = Vector3.zero);

            goldParticle.SetActive(false);
        }

        public void StopAndClaim()
        {

            StartCoinAnimation();
            ApplyMultiplier();
            // m_loadinScreen.gameObject.SetActive(true);
            // if (!m_isSpinning) return;

            // m_isSpinning = false; // Stop the Update loop movement

            // // 1. Calculate where we are right now
            // float currentX = m_pointerRect.anchoredPosition.x - m_leftX;
            // float ratio = currentX / m_barWidth;
            // int index = Mathf.FloorToInt(ratio * m_multipliers.Length);
            // index = Mathf.Clamp(index, 0, m_multipliers.Length - 1);

            // // 2. Start the animation instead of claiming immediately
            // StartCoroutine(SnapToCenterRoutine(index));
        }

        // --- NEW ANIMATION LOGIC ---
        // --- UPDATED ANIMATION LOGIC ---
        private IEnumerator SnapToCenterRoutine(int index)
        {
            // 1. Safety Check
            if (m_getmultiXpos == null || index >= m_getmultiXpos.Length) yield break;

            RectTransform targetBlock = m_getmultiXpos[index];

            // 2. Calculate Exact Target Position
            Vector3 targetWorldPos = targetBlock.position;
            Vector3 targetLocalPos = m_pointerRect.parent.InverseTransformPoint(targetWorldPos);

            float startX = m_pointerRect.anchoredPosition.x;
            float targetX = targetLocalPos.x;
            float timer = 0f;

            // 3. Move Logic
            while (timer < m_snapDuration)
            {
                timer += Time.deltaTime;
                float t = timer / m_snapDuration;

                // Use curve for smooth stop
                float curveValue = m_snapCurve.Evaluate(t);
                float nextX = Mathf.Lerp(startX, targetX, curveValue);

                m_pointerRect.anchoredPosition = new Vector2(nextX, m_pointerRect.anchoredPosition.y);
                yield return null;
            }

            // 4. Force Final Position
            m_pointerRect.anchoredPosition = new Vector2(targetX, m_pointerRect.anchoredPosition.y);

            // --- NEW: HIGHLIGHT EFFECTS (THE JUICE) ---

            // Effect A: Punch the Pointer (Make it pop!)
            StartCoroutine(PunchEffect(m_pointerRect, 1.3f, 0.25f));

            // Effect B: Punch the Winning Block (Make it pop!)
            StartCoroutine(PunchEffect(targetBlock, 1.2f, 0.25f));

            // Effect C: Punch the Text
            if (m_liveMultiplierTXT != null)
            {
                StartCoroutine(PunchEffect(m_liveMultiplierTXT.rectTransform, 1.5f, 0.25f));
            }

            // 5. Final Reward
            int selectedMultiplier = m_multipliers[index];
            Debug.Log($"Index {index} -> x{selectedMultiplier}");

            StartCoinAnimation();
            ApplyMultiplier();
        }


        // --- HELPER FUNCTION FOR HIGHLIGHTING ---
        private IEnumerator PunchEffect(RectTransform target, float strength, float duration)
        {
            Vector3 originalScale = Vector3.one; // Assuming default is 1,1,1
            float timer = 0f;

            if (StaticData.IsSleekVibrationEnabled)
                 MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);


            while (timer < duration)
            {
                timer += Time.deltaTime;
                float t = timer / duration;

                // This math creates a "Triangle" shape: 0 -> 1 -> 0
                // It goes UP to 'strength' and back DOWN to original
                float scaleAmount = Mathf.PingPong(t * 2, 1);

                float currentScale = Mathf.Lerp(1f, strength, scaleAmount);
                target.localScale = originalScale * currentScale;

                yield return null;
            }

            // Reset to exactly 1 to avoid blurry text or offset UI
            target.localScale = originalScale;
        }

        void ApplyMultiplier()
        {
            StaticData.GameCoin += UIManager.GameRewardCoin * 2;
            goldTxt.text = StaticData.GameCoin.ToString();
        }

        public void SleekOnClickContinue()
        {
            if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

            StaticData.BtnClickSoundAction?.Invoke();

            StaticData.GameCoin += UIManager.GameRewardCoin;
            goldTxt.text = StaticData.GameCoin.ToString();

            if (SleekLevelManager.Instance.Level.Number >= GameStartupManager.Instance.configData.AdSetting.LevelCound_On_Ads_Start)
            {
                int i = Random.Range(0, 20);

                    GameStartupManager.Instance.ShowInterstitial(() => UIManager.Instance.Sleek_Load_NextLevel());
            }
            else
            {
                    UIManager.Instance.Sleek_Load_NextLevel();
                
            }
        }

        public void Watch2XReward()
        {
            if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

            StaticData.BtnClickSoundAction?.Invoke();
            GameStartupManager.Instance.ShowRewarded(() => StopAndClaim());
        }

    }
}