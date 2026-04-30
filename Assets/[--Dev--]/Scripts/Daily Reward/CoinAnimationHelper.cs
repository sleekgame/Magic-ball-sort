using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using MoreMountains.NiceVibrations;

public class CoinAnimationHelper : MonoBehaviour
{

    [Header("UI References")]
    [Tooltip("The Coin UI Image Prefab to spawn")]
    public GameObject coinPrefab;
    public Transform spawnParent; // Optional: A parent transform to keep the hierarchy clean (e.g., a dedicated Canvas/Panel for coin animations)
    [Tooltip("The destination RectTransform (e.g., your top corner Gold Counter icon)")]
    public RectTransform targetCoinUI;
    public ParticleSystem particleCoinUI; // Optional: A position for where the coins should initially pop out from (e.g., center of the screen)

    [Header("Animation Settings")]
    public float spreadRadius = 100f; // How far coins explode outward first
    public float flyDuration = 0.8f;  // How long it takes to fly to the target
    public int maxVisualCoins = 10;   // Cap visual coins so it doesn't lag if reward is 1000

    /// <summary>
    /// Helper method to trigger the animation from any other script.
    /// </summary>
    public void PlayCoinAnimation(Vector3 startPosition, int rewardAmount)
    {
        int coinsToSpawn = Mathf.Min(rewardAmount, maxVisualCoins);
        StartCoroutine(SpawnAndAnimateCoins(startPosition, coinsToSpawn));
    }

    private IEnumerator SpawnAndAnimateCoins(Vector3 startPosition, int coinCount)
    {
        for (int i = 0; i < coinCount; i++)
        {
            // 1. Spawn the coin as a child of this Canvas/Panel
            GameObject coin = Instantiate(coinPrefab, spawnParent);
            coin.transform.position = startPosition;

            // 2. Start its animation
            StartCoroutine(AnimateSingleCoin(coin.transform as RectTransform));

            // 3. Stagger the spawns slightly for a "fountain" effect
            yield return new WaitForSeconds(0.05f);
        }

        yield return new WaitForEndOfFrame(); // Ensure all coins have been spawned before hiding the particleCoinUI
        // particleCoinUI.SetActive(false);
    }

    private IEnumerator AnimateSingleCoin(RectTransform coin)
    {
        Vector3 startPos = coin.position;

        // --- Phase 1: Pop Outward ---
        // Randomize an offset for an "explosion" effect
        Vector2 randomOffset = Random.insideUnitCircle * spreadRadius;
        Vector3 explodedPos = startPos + new Vector3(randomOffset.x, randomOffset.y, 0);

        float popDuration = 0.25f;
        float t = 0;
        while (t < popDuration)
        {
            t += Time.deltaTime;
            // Smooth step for a nicer pop easing
            float percent = Mathf.SmoothStep(0, 1, t / popDuration);
            coin.position = Vector3.Lerp(startPos, explodedPos, percent);
            yield return null;
        }

        // --- Phase 2: Fly to Target ---
        t = 0;
        Vector3 flyStartPos = coin.position;
        while (t < flyDuration)
        {
            t += Time.deltaTime;
            float percent = t / flyDuration;

            // Ease-In (Starts slow, speeds up towards the target)
            float easeIn = percent * percent;

            coin.position = Vector3.Lerp(flyStartPos, targetCoinUI.position, easeIn);
            yield return null;
        }
        // --- Phase 3: Cleanup ---
        // Optional: Trigger a tiny scale bump on your targetCoinUI here
        Destroy(coin.gameObject);

        if (StaticData.IsSleekVibrationEnabled)
           MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

        particleCoinUI.Play();
    }
}