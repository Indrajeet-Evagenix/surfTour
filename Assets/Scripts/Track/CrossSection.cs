using UnityEngine;

namespace SurfTour.Track
{
    /// <summary>Half-pipe surface math (design 4.3). Angles in degrees, + = right.</summary>
    public static class CrossSection
    {
        public static Vector3 Surface(in TrackFrame f, float thetaDeg, float radius)
        {
            float r = thetaDeg * Mathf.Deg2Rad;
            return f.pos + f.right * (radius * Mathf.Sin(r)) + f.up * (radius * (1f - Mathf.Cos(r)));
        }

        /// <summary>Inward normal, pointing toward the pipe axis (the rider's up).</summary>
        public static Vector3 Normal(in TrackFrame f, float thetaDeg)
        {
            float r = thetaDeg * Mathf.Deg2Rad;
            return (-f.right * Mathf.Sin(r) + f.up * Mathf.Cos(r)).normalized;
        }

        public static Vector3 Point(in TrackFrame f, float thetaDeg, float h, float radius)
            => Surface(f, thetaDeg, radius) + Normal(f, thetaDeg) * h;

        public static float LateralMeters(float dThetaDeg, float radius) => radius * Mathf.Abs(dThetaDeg) * Mathf.Deg2Rad;

        /// <summary>Local profile point (lateral, up) relative to the frame origin.</summary>
        public static Vector2 ArcPoint(float thetaDeg, float radius)
        {
            float r = thetaDeg * Mathf.Deg2Rad;
            return new Vector2(radius * Mathf.Sin(r), radius * (1f - Mathf.Cos(r)));
        }
    }
}
