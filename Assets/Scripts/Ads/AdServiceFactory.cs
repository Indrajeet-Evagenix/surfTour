using SurfTour.Config;
using SurfTour.Core;
using UnityEngine;

namespace SurfTour.Ads
{
    public static class AdServiceFactory
    {
        public static IAdService Create(GameObject host, AdTuning t, TimeController time)
        {
#if ADMOB_ENABLED && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (!t.forceMock) return new AdMobAdService(AdIds.Current, host.AddComponent<AdCoroutineHost>(), time);
#endif
            var mock = host.AddComponent<MockAdService>();
            mock.Configure(t, time);
            return mock;
        }
    }
}
