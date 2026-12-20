using System;
using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>
    /// Owns RiderState, runs sub-steps, applies collisions and the crash gate (design 5.2, 6.2, 28 finding 1).
    /// Ticked by GameController; has no Update of its own.
    /// </summary>
    public sealed class RiderController
    {
        public RiderState State;

        readonly RiderPhysics physics;
        readonly CollisionSystem collisions;
        readonly DifficultyCurve diff;
        readonly TrackPath path;
        readonly SpawnManager spawn;
        readonly ScoreKeeper score;
        CollisionHits hits;
        RunSession session;

        public event Action Crashed;
        public event Action TumbleDone;
        public event Action Jumped;
        public event Action Launched;
        public event Action Landed;
        public event Action<LandingResult> FlipLanded;
        public event Action CoinCollected;

        public RiderController(GameTuning t, DifficultyCurve diff, TrackPath path, SpawnManager spawn, ScoreKeeper score)
        {
            physics = new RiderPhysics(t);
            collisions = new CollisionSystem(t);
            this.diff = diff; this.path = path; this.spawn = spawn; this.score = score;
        }

        public void ResetForRun(RunSession s, float startS)
        {
            session = s;
            State = RiderState.Parked(startS);
            if (s != null) State.speed = diff.BaseSpeed(0f) * 0.6f;
        }

        public void IdlePose()
        {
            State.sPrev = State.s;
            State.h = 0f; State.vh = 0f; State.grounded = true;
            State.theta = 0f; State.thetaVel = 0f; State.flipAngle = 0f;
        }

        public float BaseSpeedNow => diff.BaseSpeed(session != null ? session.MaxDistance : 0f);

        public void Tick(in RiderInput input, float deltaTime, float time)
        {
            float dt = Mathf.Min(deltaTime, 0.05f);
            if (dt <= 0f || float.IsNaN(dt) || session == null) return;
            int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120f - 1e-4f));
            float sub = dt / n;
            for (int i = 0; i < n; i++)
            {
                path.GetFrame(State.s, out TrackFrame f);
                var ev = physics.Step(ref State, input, f, diff.BaseSpeed(session.MaxDistance), sub, i == 0, out LandingResult landing);
                if (State.s > session.maxS) session.maxS = State.s;
                score.SetMaxDistance(session.MaxDistance);
                if (State.grounded) session.lastGroundedTheta = State.theta;

                if ((ev & RiderEvents.Jumped) != 0) Jumped?.Invoke();
                if ((ev & RiderEvents.LandedFlip) != 0)
                {
                    score.OnFlipLanding(landing.flips, landing.perfect, time);
                    session.flipsThisRun += landing.flips;
                    FlipLanded?.Invoke(landing);
                }
                else if ((ev & RiderEvents.Landed) != 0 && (ev & RiderEvents.Crash) == 0) Landed?.Invoke();

                bool crash = (ev & RiderEvents.Crash) != 0;
                if (!crash)
                {
                    spawn.AdvanceHeads(State.sPrev);
                    hits.Clear();
                    collisions.Query(State, spawn.Obstacles, spawn.Coins, spawn.Ramps, ref hits);
                    for (int c = 0; c < hits.coinCount; c++)
                    {
                        spawn.DespawnCoin(hits.Coin(c));
                        session.coinsThisRun++;
                        score.OnCoin();
                        CoinCollected?.Invoke();
                    }
                    if (hits.rampHit)
                    {
                        RiderPhysics.Launch(ref State, hits.rampVh);
                        Launched?.Invoke();
                    }
                    if (hits.obstacleHit) crash = true;
                }

                if (crash && RiderPhysics.TryEnterCrash(ref State))
                {
                    session.CaptureCrash(State.s, State.theta, time);
                    Crashed?.Invoke();
                    break;
                }
            }
        }

        public void TickTumble(float dt)
        {
            if (RiderPhysics.TickTumble(ref State, dt)) TumbleDone?.Invoke();
        }
    }
}
