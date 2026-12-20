using System;

namespace SurfTour.Ads
{
    /// <summary>
    /// Ad abstraction (design 12.1). Callbacks run on the main thread, exactly once per Show call,
    /// possibly synchronously. Implementations pop the ad pause and clear IsShowing before any callback.
    /// </summary>
    public interface IAdService
    {
        void Initialize();
        bool IsRewardedReady { get; }
        bool IsLoadingRewarded { get; }
        bool IsInterstitialReady { get; }
        bool IsShowing { get; }
        void ShowRewarded(Action onReward, Action<string> onFail);
        void ShowInterstitial(Action<bool> onClosed);
    }
}
