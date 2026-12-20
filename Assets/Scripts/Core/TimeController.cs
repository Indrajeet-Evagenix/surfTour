using UnityEngine;

namespace SurfTour.Core
{
    /// <summary>The only writer of Time.timeScale and AudioListener.pause (design 3.3).</summary>
    public sealed class TimeController
    {
        readonly bool applyToEngine;
        float stateScale = 1f;
        int adPauseDepth;

        public TimeController(bool applyToEngine = true) { this.applyToEngine = applyToEngine; }

        public float EffectiveScale { get; private set; } = 1f;
        public bool AudioPaused { get; private set; }

        public void SetStateScale(float s) { stateScale = s; Apply(); }
        public void PushAdPause() { adPauseDepth++; Apply(); }
        public void PopAdPause() { if (adPauseDepth > 0) adPauseDepth--; Apply(); }

        void Apply()
        {
            bool p = adPauseDepth > 0;
            EffectiveScale = p ? 0f : stateScale;
            AudioPaused = p;
            if (applyToEngine)
            {
                Time.timeScale = EffectiveScale;
                AudioListener.pause = AudioPaused;
            }
        }
    }
}
