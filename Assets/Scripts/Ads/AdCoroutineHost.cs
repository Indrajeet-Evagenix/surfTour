using System;
using UnityEngine;

namespace SurfTour.Ads
{
    /// <summary>
    /// Runs AdMob retry coroutines and a once-per-second Tick (design 12.3). Has no AdMob types,
    /// so it compiles in every build; it is only added in AdMob builds.
    /// </summary>
    public sealed class AdCoroutineHost : MonoBehaviour
    {
        public Action Tick;
        float accum;

        void Update()
        {
            accum += Time.unscaledDeltaTime;
            if (accum < 1f) return;
            accum = 0f;
            Tick?.Invoke();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) Tick?.Invoke();
        }
    }
}
