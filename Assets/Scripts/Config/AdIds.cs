namespace SurfTour.Config
{
    /// <summary>Google's public AdMob test IDs. App IDs go into the plugin's settings asset, not here.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class AdIds
    {
        // TODO(release): replace with real unit IDs
        public readonly string Rewarded;
        public readonly string Interstitial;

        AdIds(string rewarded, string interstitial) { Rewarded = rewarded; Interstitial = interstitial; }

        public static readonly AdIds Android = new AdIds(
            "ca-app-pub-3940256099942544/5224354917",
            "ca-app-pub-3940256099942544/1033173712");

        public static readonly AdIds IOS = new AdIds(
            "ca-app-pub-3940256099942544/1712485313",
            "ca-app-pub-3940256099942544/4411468910");

#if UNITY_IOS
        public static readonly AdIds Current = IOS;
#elif UNITY_ANDROID
        public static readonly AdIds Current = Android;
#else
        public static readonly AdIds Current = Android;
#endif
    }
}
