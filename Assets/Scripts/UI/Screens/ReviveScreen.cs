using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>Revive offer with countdown, ad and coin options (design 7).</summary>
    public sealed class ReviveScreen : ScreenBase
    {
        UIButton adButton, coinButton, skipButton;
        Image ring;
        Text number;
        float remaining, pollTimer;
        int shownSecond = -1;
        RunSession issuedFor;

        static readonly string[] Numbers = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" };

        protected override void BuildContent(Transform fullBleed)
        {
            MakeBackdrop(fullBleed, new Color(0.1f, 0f, 0f, 0.6f));
            var title = ui.Text(rect, "Title", "CRASHED!", 120, DesertPalette.UiGold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 560), new Vector2(900, 160));

            var ringBg = ui.Image(rect, "RingBg", new Color(1, 1, 1, 0.15f), ui.circle);
            UIFactory.Place(ringBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(300, 300));
            ring = ui.Image(rect, "Ring", DesertPalette.UiPrimary, ui.circle);
            UIFactory.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(300, 300));
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = 2; ring.fillClockwise = false;
            var inner = ui.Image(rect, "Inner", new Color(0.15f, 0.08f, 0.05f, 1f), ui.circle);
            UIFactory.Place(inner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(230, 230));
            number = ui.Text(rect, "Number", "5", 120, Color.white);
            UIFactory.Place(number.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(230, 160));

            adButton = ui.Button(rect, "WatchAd", "WATCH AD TO REVIVE", new Vector2(840, 170), DesertPalette.UiPrimary, OnWatchAd, 54);
            UIFactory.Place(adButton.rect, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(840, 170));
            coinButton = ui.Button(rect, "CoinRevive", "REVIVE FOR 100 COINS", new Vector2(840, 150), DesertPalette.UiSecondary, OnCoins, 50);
            UIFactory.Place(coinButton.rect, new Vector2(0.5f, 0.5f), new Vector2(0, -210), new Vector2(840, 150));
            skipButton = ui.Button(rect, "Skip", "SKIP", new Vector2(360, 110), new Color(0, 0, 0, 0.25f), OnSkip, 50);
            UIFactory.Place(skipButton.rect, new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(360, 110));
        }

        protected override void OnShow()
        {
            remaining = ctx.revive.OfferSeconds;
            AwaitingCallback = false;
            pollTimer = 0f;
            shownSecond = -1;
            SetButtonsInteractable(true);
            Evaluate();
        }

        void SetButtonsInteractable(bool on)
        {
            adButton.Interactable = on; coinButton.Interactable = on; skipButton.Interactable = on;
        }

        void Evaluate()
        {
            var s = ctx.controller.Session;
            bool adOffer = ctx.revive.AdOfferAvailable(s, ctx.ads);
            adButton.SetActive(adOffer);
            if (adOffer)
            {
                bool ready = ctx.ads.IsRewardedReady;
                adButton.SetLabel(ready ? "WATCH AD TO REVIVE" : "AD LOADING...");
                adButton.Interactable = ready && !AwaitingCallback;
            }
            bool coinOffer = ctx.revive.CanCoinRevive(s, ctx.wallet);
            coinButton.SetActive(coinOffer);
            if (coinOffer) coinButton.SetLabel("REVIVE FOR " + ctx.revive.CoinReviveCost(s) + " COINS");
        }

        public override void Tick(float udt)
        {
            if (ctx.ads.IsShowing || AwaitingCallback) return;
            remaining -= Mathf.Min(udt, 0.1f);
            float total = Mathf.Max(0.01f, ctx.revive.OfferSeconds);
            ring.fillAmount = Mathf.Clamp01(remaining / total);
            int sec = Mathf.Clamp(Mathf.CeilToInt(remaining), 0, Numbers.Length - 1);
            if (sec != shownSecond) { shownSecond = sec; number.text = Numbers[sec]; }
            pollTimer += udt;
            if (pollTimer >= 0.5f) { pollTimer = 0f; Evaluate(); }
            if (remaining <= 0f) ctx.controller.FinishRun();
        }

        void OnWatchAd()
        {
            if (AwaitingCallback) return;
            AwaitingCallback = true;
            SetButtonsInteractable(false);
            issuedFor = ctx.controller.Session;
            ctx.ads.ShowRewarded(OnAdReward, OnAdFail);
        }

        void OnAdReward()
        {
            AwaitingCallback = false;
            var current = ctx.controller.Session;
            if (!ReviveService.CanGrantAdRevive(ctx.controller.State, issuedFor, current))
            {
                GameLog.Info("Dropped stale ad reward");
                return;
            }
            current.adReviveUsed = true;
            current.rewardedWatchedThisRun = true;
            ctx.controller.ApplyRevive();
        }

        void OnAdFail(string reason)
        {
            AwaitingCallback = false;
            SetButtonsInteractable(true);
            if (ctx.controller.State != GameState.ReviveOffer) return;
            GameLog.Info("Rewarded ad failed: " + reason);
            ctx.uiRoot.ShowToast("Ad not available");
            Evaluate();
        }

        void OnCoins()
        {
            if (AwaitingCallback) return;
            if (ctx.revive.TryPayCoinRevive(ctx.controller.Session, ctx.wallet))
            {
                ctx.save.SaveNow();
                ctx.controller.ApplyRevive();
            }
            else ctx.uiRoot.ShowToast("Not enough coins");
        }

        void OnSkip()
        {
            if (AwaitingCallback) return;
            ctx.controller.FinishRun();
        }

        public override bool OnBack() { OnSkip(); return true; }
    }
}
