using UnityEngine;

namespace SurfTour.Track
{
    /// <summary>One 1 m centreline sample.</summary>
    public struct TrackSample
    {
        public Vector3 pos, fwd, right, up;
        public float yawRate;    // deg per m
        public float groundGap;  // clearance + bump, metres between centreline and ground
    }

    /// <summary>Interpolated frame at an arbitrary s.</summary>
    public struct TrackFrame
    {
        public Vector3 pos, fwd, right, up;
        public float yawRate;
        public float groundGap;
    }
}
