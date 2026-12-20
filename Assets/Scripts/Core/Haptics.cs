using UnityEngine;

namespace SurfTour.Core
{
    /// <summary>Stateless crash vibration (design 11.6).</summary>
    public static class Haptics
    {
        public static void Crash(bool enabled)
        {
            if (!enabled) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
