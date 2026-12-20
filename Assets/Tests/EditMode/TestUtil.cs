using SurfTour.Config;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Tests
{
    static class TestUtil
    {
        public static GameTuning Tuning()
        {
            var t = ScriptableObject.CreateInstance<GameTuning>();
            t.Sanitize(false);
            return t;
        }

        /// <summary>Straight frame along +Z at the origin.</summary>
        public static TrackFrame Straight(float yawRate = 0f)
        {
            return new TrackFrame { pos = Vector3.zero, fwd = Vector3.forward, right = Vector3.right, up = Vector3.up, yawRate = yawRate };
        }
    }
}
