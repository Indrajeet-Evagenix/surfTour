using SurfTour.Ads;
using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Gameplay;
using SurfTour.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>Run summary, double coins and the paced interstitial on leave (design 12.4, 12.5).</summary>
    public sealed class GameOverScreen : ScreenBase
    {
        Text scoreText, bestText, statsText, coinsText;
        UIButton doubleButton, retryButton, homeButton;
        float pollTimer, pulse, countTimer;
        int countFrom, countTo;
        RunSession issuedFor;
        bool newBest;

        protected override void BuildContent(Transform fullBleed)
        {
            MakeBackdrop(fullBleed, new Color(0.08f, 0.04f, 0.02f, 0.75f));
            var title = ui.Text(rect, "Title", "RUN COMPLETE", 90, Color.white);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 640), new Vector2(1000, 120));
            scoreText = ui.Text(rect, "Score", "0", 120, DesertPalette.UiGold);
            UIFactory.Place(scoreText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 490), new Vector2(1000, 160));
            bestText = ui.Text(rect, "Best", "", 56, Color.white);
            UIFactory.Place(bestText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 360), new Vector2(1000, 80));
            statsText = ui.Text(rect, "Stats", "", 46, new Color(1f, 0.93f, 0.8f), TextAnchor.MiddleCenter, false);
            UIFactory.Place(statsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 240), new Vector2(1000, 80));
            coinsText = ui.Text(rect, "Coins", "", 56, DesertPalette.UiGold);
            UIFactory.Place(coinsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1000, 80));

            doubleButton = ui.Button(rect, "Double", "DOUBLE COINS (AD) +0", new Vector2(840, 150), DesertPalette.UiSecondary, OnDouble, 48);
            UIFactory.Place(doubleButton.rect, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(840, 150));
            retryButton = ui.Button(rect, "Retry", "RETRY", new Vector2(640, 170), DesertPalette.UiPrimary, () => Leave(true), 70);
            UIFactory.Place(retryButton.rect, new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(640, 170));
            homeButton = ui.Button(rect, "Home", "HOME", new Vector2(640, 140), new Color(0, 0, 0, 0.3f), () => Leave(false), 56);
            UIFactory.Place(homeButton.rect, new Vector2(0.5f, 0.5f), new Vector2(0, -420), new Vector2(640, 140));
        }

        protected override void OnShow()
        {
            AwaitingCallback = false;
            retryButton.Interactable = true; homeButton.Interactable = true;
            var s = ctx.controller.Session;
            if (s == null) return;
            scoreText.text = s.finalScore.ToString();
            newBest = s.isNewBest;
            bestText.text = newBest ? "NEW BEST!" : "BEST " + s.previousBest;
            bestText.color = newBest ? (Color)DesertPalette.UiGold : Color.white;
            statsText.text = Mathf.FloorToInt(s.MaxDistance) + " m   -   " + s.flipsThisRun + " FLIPS";
            coinsText.text = "+" + s.coinsThisRun + " COINS";
            countTimer = 0f;
            pollTimer = 0f;
            EvaluateDouble();
        }

        void EvaluateDouble()
        {
            var s = ctx.controller.Session;
            bool visible = s != null && s.coinsThisRun > 0 && !s.doubleCoinsUsed;
            doubleButton.SetActive(visible);
            if (!visible) return;
            bool ready = ctx.ads.IsRewardedReady;
            doubleButton.SetLabel(ready ? "DOUBLE COINS (AD) +" + s.coinsThisRun : "AD LOADING...");
            doubleButton.Interactable = ready && !AwaitingCallback;
        }

        public override void Tick(float udt)
        {
            if (newBest)
            {
                pulse += udt;
                float k = 1f + 0.06f * Mathf.Sin(pulse * 5f);
                bestText.rectTransform.localScale = new Vector3(k, k, 1f);
            }
            if (countTimer > 0f)
            {
                countTimer -= udt;
                int v = (int)Mathf.Lerp(countTo, countFrom, Mathf.Clamp01(countTimer / 0.6f));
                coinsText.text = "+" + v + " COINS";
            }
            if (AwaitingCallback || ctx.ads.IsShowing) return;
            pollTimer += udt;
            if (pollTimer >= 0.5f) { pollTimer = 0f; EvaluateDouble(); }
        }

        void OnDouble()
        {
            if (AwaitingCallback) return;
            AwaitingCallback = true;
            doubleButton.Interactable = false; retryButton.Interactable = false; homeButton.Interactable = false;
            issuedFor = ctx.controller.Session;
            ctx.ads.ShowRewarded(OnDoubleReward, OnDoubleFail);
        }

        void OnDoubleReward()
        {
            AwaitingCallback = false;
            retryButton.Interactable = true; homeButton.Interactable = true;
            var s = ctx.controller.Session;
            if (!ReviveService.CanGrantDoubleCoins(ctx.controller.State, issuedFor, s))
            {
                GameLog.Info("Dropped stale ad reward");
                EvaluateDouble();
                return;
            }
            ctx.wallet.Add(s.coinsThisRun);
            ctx.save.Data.stats.totalCoinsEarned = Wallet.SatAdd(ctx.save.Data.stats.totalCoinsEarned, s.coinsThisRun);
            s.doubleCoinsUsed = true;
            s.rewardedWatchedThisRun = true;
            ctx.save.MarkDirty();
            ctx.save.SaveNow();
            countFrom = s.coinsThisRun; countTo = s.coinsThisRun * 2; countTimer = 0.6f;
            EvaluateDouble();
        }

        void OnDoubleFail(string reason)
        {
            AwaitingCallback = false;
            retryButton.Interactable = true; homeButton.Interactable = true;
            ctx.uiRoot.ShowToast("Ad not available");
            EvaluateDouble();
        }

        void Leave(bool retry)
        {
            if (AwaitingCallback) return;
            var s = ctx.controller.Session;
            var counters = ctx.save.Data.ads;
            bool watched = s != null && s.rewardedWatchedThisRun;
            if (AdPacingPolicy.ShouldShowInterstitial(counters, watched, ctx.ads.IsInterstitialReady, ctx.tuning.ads))
            {
                AwaitingCallback = true;
                doubleButton.Interactable = false; retryButton.Interactable = false; homeButton.Interactable = false;
                ctx.ads.ShowInterstitial(shown =>
                {
                    AwaitingCallback = false;
                    if (shown)
                    {
                        counters.runsSinceInterstitial = 0;
                        counters.interstitialsShown++;
                        ctx.save.MarkDirty();
                        ctx.save.SaveNow();
                    }
                    Proceed(retry);
                });
                return;
            }
            Proceed(retry);
        }

        void Proceed(bool retry)
        {
            if (retry) ctx.controller.RetryRun();
            else ctx.controller.GoHome();
        }

        public override bool OnBack() { Leave(false); return true; }
    }
}
