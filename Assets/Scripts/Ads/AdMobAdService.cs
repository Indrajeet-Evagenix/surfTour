#if ADMOB_ENABLED
using System;
using System.Collections;
using GoogleMobileAds.Api;
using SurfTour.Config;
using SurfTour.Core;
using UnityEngine;

namespace SurfTour.Ads
{
    /// <summary>Google Mobile Ads (v11.x) implementation (design 12.3). Compiled only with ADMOB_ENABLED.</summary>
    public sealed class AdMobAdService : IAdService
    {
        readonly AdIds ids;
        readonly AdCoroutineHost host;
        readonly TimeController time;

        RewardedAd rewarded;
        InterstitialAd interstitial;
        bool rewardedLoading, interstitialLoading;
        float rewardedRetryAt;
        int rewardedAttempt, interstitialAttempt;
        DateTime rewardedLoadedAtUtc, interstitialLoadedAtUtc;

        public bool IsShowing { get; private set; }

        public AdMobAdService(AdIds ids, AdCoroutineHost host, TimeController time)
        {
            this.ids = ids; this.host = host; this.time = time;
            host.Tick = Tick;
        }

        public void Initialize()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ => { LoadRewarded(); LoadInterstitial(); });
        }

        public bool IsRewardedReady => !IsShowing && rewarded != null && rewarded.CanShowAd();
        public bool IsLoadingRewarded => rewardedLoading || (rewardedRetryAt > 0f && rewardedRetryAt - Time.realtimeSinceStartup <= 8f);
        public bool IsInterstitialReady => !IsShowing && interstitial != null && interstitial.CanShowAd();

        IEnumerator RetryAfter(float delay, Action action, bool isRewarded)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (isRewarded) rewardedRetryAt = 0f;
            action();
        }

        void LoadRewarded()
        {
            if (rewardedLoading) return;
            rewardedLoading = true;
            RewardedAd.Load(ids.Rewarded, new AdRequest(), (ad, err) =>
            {
                rewardedLoading = false;
                if (err != null || ad == null)
                {
                    GameLog.Warn("Rewarded load failed: " + (err != null ? err.GetMessage() : "null ad"));
                    rewardedAttempt++;
                    float delay = Mathf.Min(64f, 1 << Mathf.Min(rewardedAttempt, 6));
                    rewardedRetryAt = Time.realtimeSinceStartup + delay;
                    host.StartCoroutine(RetryAfter(delay, LoadRewarded, true));
                    return;
                }
                rewarded = ad;
                rewardedLoadedAtUtc = DateTime.UtcNow;
                rewardedAttempt = 0;
                rewardedRetryAt = 0f;
            });
        }

        void LoadInterstitial()
        {
            if (interstitialLoading) return;
            interstitialLoading = true;
            InterstitialAd.Load(ids.Interstitial, new AdRequest(), (ad, err) =>
            {
                interstitialLoading = false;
                if (err != null || ad == null)
                {
                    GameLog.Warn("Interstitial load failed: " + (err != null ? err.GetMessage() : "null ad"));
                    interstitialAttempt++;
                    float delay = Mathf.Min(64f, 1 << Mathf.Min(interstitialAttempt, 6));
                    host.StartCoroutine(RetryAfter(delay, LoadInterstitial, false));
                    return;
                }
                interstitial = ad;
                interstitialLoadedAtUtc = DateTime.UtcNow;
                interstitialAttempt = 0;
            });
        }

        void Tick()
        {
            if (IsShowing) return;
            if (rewarded != null && !rewardedLoading &&
                (!rewarded.CanShowAd() || (DateTime.UtcNow - rewardedLoadedAtUtc).TotalMinutes >= 55))
            {
                rewarded.Destroy(); rewarded = null;
                GameLog.Info("Rewarded ad expired; reloading");
                LoadRewarded();
            }
            if (interstitial != null && !interstitialLoading &&
                (!interstitial.CanShowAd() || (DateTime.UtcNow - interstitialLoadedAtUtc).TotalMinutes >= 55))
            {
                interstitial.Destroy(); interstitial = null;
                GameLog.Info("Interstitial ad expired; reloading");
                LoadInterstitial();
            }
        }

        public void ShowRewarded(Action onReward, Action<string> onFail)
        {
            if (IsShowing) { onFail?.Invoke("busy"); return; }
            if (rewarded == null || !rewarded.CanShowAd()) { onFail?.Invoke("not_ready"); return; }
            var ad = rewarded;
            bool earned = false, resolved = false;
            ad.OnAdFullScreenContentClosed += () =>
            {
                if (resolved) return;
                resolved = true;
                EndShow();
                ad.Destroy(); rewarded = null; LoadRewarded();
                if (earned) onReward?.Invoke(); else onFail?.Invoke("closed");
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                if (resolved) return;
                resolved = true;
                EndShow();
                ad.Destroy(); rewarded = null; LoadRewarded();
                GameLog.Warn("Rewarded show failed: " + error.GetMessage());
                onFail?.Invoke(error.GetMessage());
            };
            IsShowing = true;
            time.PushAdPause();
            ad.Show(r => earned = true);
        }

        public void ShowInterstitial(Action<bool> onClosed)
        {
            if (IsShowing || interstitial == null || !interstitial.CanShowAd()) { onClosed?.Invoke(false); return; }
            var ad = interstitial;
            bool resolved = false;
            ad.OnAdFullScreenContentClosed += () =>
            {
                if (resolved) return;
                resolved = true;
                EndShow();
                ad.Destroy(); interstitial = null; LoadInterstitial();
                onClosed?.Invoke(true);
            };
            ad.OnAdFullScreenContentFailed += error =>
            {
                if (resolved) return;
                resolved = true;
                EndShow();
                ad.Destroy(); interstitial = null; LoadInterstitial();
                GameLog.Warn("Interstitial show failed: " + error.GetMessage());
                onClosed?.Invoke(false);
            };
            IsShowing = true;
            time.PushAdPause();
            ad.Show();
        }

        void EndShow()
        {
            IsShowing = false;
            time.PopAdPause();
        }
    }
}
#endif
