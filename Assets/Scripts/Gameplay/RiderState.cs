using System;

namespace SurfTour.Gameplay
{
    public struct RiderState
    {
        public float s, sPrev, theta, thetaTarget, thetaVel, h, vh, speed, boost;
        public bool grounded, crashed, flipTouchArmed, holdSpinning;
        public float flipAngle, flipAutoRemaining, airTime, invulnTimer, sinceLastLanding, tumbleTimer;
        public bool tumbleDoneRaised;

        public static RiderState Parked(float s)
        {
            var st = new RiderState();
            st.s = st.sPrev = s;
            st.grounded = true;
            return st;
        }
    }

    [Flags]
    public enum RiderEvents { None = 0, Jumped = 1, Launched = 2, Landed = 4, LandedFlip = 8, Crash = 16, Swiped = 32 }
}
