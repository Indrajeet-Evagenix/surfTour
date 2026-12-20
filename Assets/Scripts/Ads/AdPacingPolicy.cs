using SurfTour.Config;
using SurfTour.Save;

namespace SurfTour.Ads
{
    /// <summary>Interstitial eligibility (design 12.4).</summary>
    public static class AdPacingPolicy
    {
        public static bool ShouldShowInterstitial(AdCounters c, bool rewardedWatchedThisRun, bool interstitialReady, AdTuning t)
            => c != null
            && c.lifetimeRuns >= t.interstitialMinLifetimeRuns
            && c.runsSinceInterstitial >= t.interstitialEveryNRuns
            && !rewardedWatchedThisRun
            && interstitialReady;
    }
}
