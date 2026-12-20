using SurfTour.Config;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>Pure rider simulation in track space (design 5.2, 5.3, 28 finding 1).</summary>
    public sealed class RiderPhysics
    {
        public const float TumbleSeconds = 0.8f;

        readonly RiderTuning r;
        readonly InputTuning inp;
        readonly float thetaMax;

        public RiderPhysics(GameTuning t)
        {
            r = t.rider; inp = t.input; thetaMax = t.track.riderMaxAngle;
        }

        public float ThetaMax => thetaMax;

        static float Sign(float v) => v > 0f ? 1f : v < 0f ? -1f : 0f;

        /// <summary>
        /// One sub-step. Input edges (drag, began, ended, swipes) apply only when firstSubStep is true.
        /// </summary>
        public RiderEvents Step(ref RiderState st, in RiderInput input, in TrackFrame f, float baseSpeed, float dt,
                                bool firstSubStep, out LandingResult landing)
        {
            landing = default;
            var ev = RiderEvents.None;
            if (dt <= 0f || float.IsNaN(dt)) return ev;

            bool wasGrounded = st.grounded;
            bool consumedSwipe = false;
            float drag = firstSubStep ? input.dragDeltaX : 0f;
            bool began = firstSubStep && input.touchBegan;
            bool ended = firstSubStep && input.touchEnded;
            bool swipeUp = firstSubStep && input.swipeUp;
            bool swipeVertical = firstSubStep && input.swipeVertical;

            // 1. speed
            float targetSpeed = baseSpeed + st.boost;
            st.speed = Mathf.MoveTowards(st.speed, targetSpeed, r.speedAccel * dt);
            st.boost = Mathf.Max(0f, st.boost - r.boostDecay * dt);

            // 2. steering target
            if (input.touching && firstSubStep)
                st.thetaTarget += drag * r.steerDegPerScreen * (st.grounded ? 1f : r.airSteerFactor);

            bool steeringOutward = input.touching && input.dragDeltaX * Sign(st.thetaTarget) > inp.wallHoldDragEps;
            if (st.grounded && !steeringOutward && Mathf.Abs(st.thetaTarget) > r.wallHoldAngle)
                st.thetaTarget = Sign(st.thetaTarget) * Mathf.Max(r.wallHoldAngle, Mathf.Abs(st.thetaTarget) - r.wallSlideBack * dt);

            if (st.grounded)
                st.thetaTarget += -r.curveDrift * f.yawRate * st.speed * dt;

            st.thetaTarget = Mathf.Clamp(st.thetaTarget, -thetaMax, thetaMax);

            // 3. lateral motion
            float maxRate = st.grounded ? r.maxLateralRate : r.airLateralRate;
            st.theta = Mathf.SmoothDamp(st.theta, st.thetaTarget, ref st.thetaVel, r.steerSmooth, maxRate, dt);
            if (st.theta > thetaMax) { st.theta = thetaMax; st.thetaVel = 0f; }
            else if (st.theta < -thetaMax) { st.theta = -thetaMax; st.thetaVel = 0f; }

            // 4. forward
            st.sPrev = st.s;
            st.s += st.speed * dt;
            st.sinceLastLanding += dt;

            // 5. jump
            if (swipeUp && wasGrounded && st.grounded)
            {
                st.vh = r.jumpVel;
                st.grounded = false;
                st.flipTouchArmed = false;
                st.airTime = 0f;
                consumedSwipe = true;
                ev |= RiderEvents.Jumped;
            }

            // 7. airborne
            if (!st.grounded)
            {
                st.airTime += dt;
                st.vh -= r.gravity * dt;
                st.h += st.vh * dt;

                if (began && !wasGrounded) st.flipTouchArmed = true;

                if (swipeVertical && !wasGrounded && !consumedSwipe)
                {
                    st.flipAutoRemaining += 360f;
                    ev |= RiderEvents.Swiped;
                }

                bool wasSpinning = st.holdSpinning;
                if (ended) st.flipTouchArmed = false;
                st.holdSpinning = st.flipTouchArmed && input.hold;

                if (st.holdSpinning)
                {
                    st.flipAngle += r.flipRate * dt;
                }
                else if (st.flipAutoRemaining > 0f)
                {
                    float d = Mathf.Min(st.flipAutoRemaining, r.flipRate * dt);
                    st.flipAngle += d;
                    st.flipAutoRemaining -= d;
                }

                if (ended && wasSpinning)
                {
                    float rem = 360f * Mathf.Ceil(st.flipAngle / 360f) - st.flipAngle;
                    if (rem > 0f && rem <= r.flipAssistDeg)
                        st.flipAutoRemaining = Mathf.Max(st.flipAutoRemaining, rem);
                }

                if (st.h <= 0f && st.vh < 0f)
                {
                    st.h = 0f; st.vh = 0f;
                    st.grounded = true;
                    landing = LandingEvaluator.Evaluate(st.flipAngle, r.perfectTol, r.okTol);
                    if (landing.kind == LandingKind.Crash && st.invulnTimer > 0f) landing.kind = LandingKind.Clean;
                    ev |= RiderEvents.Landed;
                    if (landing.kind == LandingKind.Crash) ev |= RiderEvents.Crash;
                    else if (landing.kind == LandingKind.Success)
                    {
                        st.boost = Mathf.Min(r.boostMax, st.boost + landing.flips * r.boostPerFlip + (landing.perfect ? r.boostPerfect : 0f));
                        ev |= RiderEvents.LandedFlip;
                    }
                    st.flipAngle = 0f; st.flipAutoRemaining = 0f; st.airTime = 0f;
                    st.holdSpinning = false; st.flipTouchArmed = false;
                    st.sinceLastLanding = 0f;
                }
            }
            else
            {
                // 8. grounded
                st.h = 0f; st.vh = 0f;
            }

            // 9. invulnerability
            st.invulnTimer = Mathf.Max(0f, st.invulnTimer - dt);
            return ev;
        }

        /// <summary>Ramp launch (design 5.2 step 6).</summary>
        public static void Launch(ref RiderState st, float vh)
        {
            st.vh = vh;
            st.grounded = false;
            st.h = Mathf.Max(st.h, 0.05f);
            st.flipTouchArmed = false;
            st.airTime = 0f;
        }

        /// <summary>Crash gate: true only on the first crash until the state is restored by a revive.</summary>
        public static bool TryEnterCrash(ref RiderState st)
        {
            if (st.crashed) return false;
            st.crashed = true;
            st.tumbleTimer = TumbleSeconds;
            st.tumbleDoneRaised = false;
            return true;
        }

        /// <summary>Counts the tumble down. Returns true exactly once, when it reaches 0.</summary>
        public static bool TickTumble(ref RiderState st, float dt)
        {
            if (st.tumbleDoneRaised || !st.crashed) return false;
            st.tumbleTimer -= Mathf.Max(0f, dt);
            if (st.tumbleTimer > 0f) return false;
            st.tumbleTimer = 0f;
            st.tumbleDoneRaised = true;
            return true;
        }
    }
}
