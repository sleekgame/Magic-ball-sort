using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public static class AppData
{
    public static void OpenScreen(CanvasGroup screen)
    {
        if (screen == null) return;

        // stop any previous animations
        screen.DOKill();

        // 1. Setup Initial State
        screen.gameObject.SetActive(true);
        screen.alpha = 0f;
        screen.transform.localScale = Vector3.one * 0.9f; // Start slightly smaller

        // 2. Block Clicks (so user can't click while animating)
        screen.interactable = false;
        screen.blocksRaycasts = true; // Block clicks to screens BEHIND this one

        // 3. Animate
        Sequence seq = DOTween.Sequence();
        seq.SetUpdate(true); // Ignore time scale

        // Fade In + Scale Up
        seq.Join(screen.DOFade(1f, 0.3f).SetEase(Ease.OutQuad));
        seq.Join(screen.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack));

        // 4. Enable Interaction when done
        seq.OnComplete(() =>
        {
            screen.interactable = true;
        });
    }



    public static void RunPopupAnimation(OpenAnimTrans trans, bool isOpening, System.Action onCompleteCallback)
    {
        // Kill any existing animations on these objects to prevent conflicts
        trans.m_popup.DOKill();
        trans.m_bgBack.DOKill();
        foreach (var t in trans.m_openAnimTrans) t.DOKill();

        Sequence seq = DOTween.Sequence();
        seq.AppendInterval(.25f);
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
            seq.Append(trans.m_bgBack.DOFade(0.8f, 0.3f));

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

    // =========================================================
    // 2. CLOSE (REMOVE) SCREEN
    // =========================================================
    public static void CloseScreen(CanvasGroup screen)
    {
        if (screen == null) return;

        screen.DOKill();

        // 1. Disable Interaction immediately
        screen.interactable = false;
        screen.blocksRaycasts = false; // Allow clicks to pass through to screen behind

        // 2. Animate Out
        Sequence seq = DOTween.Sequence();
        seq.SetUpdate(true);

        // Fade Out + Scale Down
        seq.Join(screen.DOFade(0f, 0.2f).SetEase(Ease.InQuad));
        seq.Join(screen.transform.DOScale(0.9f, 0.2f).SetEase(Ease.InQuad));

        // 3. Deactivate when done
        seq.OnComplete(() =>
        {
            screen.gameObject.SetActive(false);
            screen.transform.localScale = Vector3.one; // Reset for next time
        });
    }

    public static void SwitchScreen(CanvasGroup currentScreen, CanvasGroup nextScreen)
    {
        // 1. Close the Current Screen (if it exists)
        if (currentScreen != null)
        {
            AnimateScreen(currentScreen, false);
        }

        // 2. Open the Next Screen
        if (nextScreen != null)
        {
            AnimateScreen(nextScreen, true);
        }
    }

    // =========================================================
    // 2. HELPER METHOD: Handles the animation logic
    // =========================================================
    private static void AnimateScreen(CanvasGroup cg, bool isOpen)
    {
        // Stop any running animations on this screen to prevent glitches
        cg.DOKill();
        cg.transform.DOKill();

        if (isOpen)
        {
            // === OPENING ===
            cg.gameObject.SetActive(true);       // 1. Activate
            cg.alpha = 0f;                       // 2. Reset Alpha
            cg.interactable = false;             // 3. Block clicks until finished
            cg.blocksRaycasts = true;

            // Optional: Start slightly smaller for a "Zoom In" effect
            cg.transform.localScale = Vector3.one * 0.92f;

            // Sequence
            Sequence seq = DOTween.Sequence();
            seq.SetUpdate(true); // Ignore TimeScale (pause)

            // Fade In + Scale Up
            seq.Join(cg.DOFade(1f, 0.4f).SetEase(Ease.OutQuad));
            seq.Join(cg.transform.DOScale(1f, 0.4f).SetEase(Ease.OutBack));

            seq.OnComplete(() =>
            {
                cg.interactable = true; // Allow clicks when done
            });
        }
        else
        {
            // === CLOSING ===
            cg.interactable = false; // Block clicks immediately
            cg.blocksRaycasts = false;

            Sequence seq = DOTween.Sequence();
            seq.SetUpdate(true);

            // Fade Out + Scale Down slightly
            seq.Join(cg.DOFade(0f, 0.3f).SetEase(Ease.InQuad));
            seq.Join(cg.transform.DOScale(0.92f, 0.3f).SetEase(Ease.InQuad));

            seq.OnComplete(() =>
            {
                cg.gameObject.SetActive(false); // Deactivate only after animation
                cg.transform.localScale = Vector3.one; // Reset scale for next time
            });
        }
    }
}
