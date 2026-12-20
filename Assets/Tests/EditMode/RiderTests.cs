using NUnit.Framework;
using SurfTour.Config;
using SurfTour.Gameplay;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Tests
{
    public class RiderPhysicsTests
    {
        const float Dt = 1f / 120f;
        GameTuning t;
        RiderPhysics ph;

        [SetUp] public void Setup() { t = TestUtil.Tuning(); ph = new RiderPhysics(t); }

        RiderEvents Run(ref RiderState st, RiderInput first, RiderInput rest, float seconds, float yawRate = 0f, float speed = 20f)
        {
            var f = TestUtil.Straight(yawRate);
            var all = RiderEvents.None;
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++)
                all |= ph.Step(ref st, i == 0 ? first : rest, f, speed, Dt, true, out _);
            return all;
        }

        static RiderState Grounded() { var s = RiderState.Parked(10f); s.speed = 20f; return s; }

        [Test]
        public void DragClampsTarget()
        {
            var st = Grounded();
            var drag = new RiderInput { touching = true, dragDeltaX = 0.5f };
            ph.Step(ref st, drag, TestUtil.Straight(), 20f, Dt, true, out _);
            Assert.AreEqual(68f, st.thetaTarget, 1e-3f);
        }

        [Test]
        public void ReleaseSlidesBackToWallHold()
        {
            var st = Grounded(); st.theta = st.thetaTarget = 60f;
            Run(ref st, default, default, 1.5f);
            Assert.LessOrEqual(st.theta, 20.5f);
            Run(ref st, default, default, 2f);
            Assert.AreEqual(20f, st.theta, 0.5f);
        }

        [Test]
        public void StillFingerDoesNotHoldWall()
        {
            var st = Grounded(); st.theta = st.thetaTarget = 68f;
            var hold = new RiderInput { touching = true, hold = true };
            Run(ref st, hold, hold, 2f);
            Assert.LessOrEqual(st.theta, 20.5f);
        }

        [Test]
        public void OutwardDragHoldsWall()
        {
            var st = Grounded(); st.theta = st.thetaTarget = 68f;
            var f = TestUtil.Straight();
            var drag = new RiderInput { touching = true, dragDeltaX = 0.01f };
            for (int frame = 0; frame < 120; frame++)
                for (int k = 0; k < 2; k++) ph.Step(ref st, drag, f, 20f, Dt, k == 0, out _);
            Assert.Greater(st.thetaTarget, 60f);
        }

        [Test]
        public void CurveDriftOutwardButCannotPin()
        {
            var st = Grounded(); st.speed = 36f;
            var f = TestUtil.Straight(1.3f);
            ph.Step(ref st, default, f, 36f, Dt, true, out _);
            Assert.Less(st.thetaTarget, 0f, "right turn pushes to the left wall");

            var w = Grounded(); w.speed = 36f; w.theta = w.thetaTarget = -68f;
            Run(ref w, default, default, 3f, 1.3f, 36f);
            Assert.Greater(w.theta, -60f);
        }

        [Test]
        public void JumpPeakAndAirTime()
        {
            var st = Grounded();
            var f = TestUtil.Straight();
            var swipe = new RiderInput { touching = true, swipeUp = true, swipeVertical = true };
            float peak = 0f, time = 0f;
            var ev = ph.Step(ref st, swipe, f, 20f, Dt, true, out _);
            Assert.IsTrue((ev & RiderEvents.Jumped) != 0);
            time += Dt;
            LandingResult land = default;
            for (int i = 0; i < 400 && !st.grounded; i++)
            {
                ev = ph.Step(ref st, default, f, 20f, Dt, true, out land);
                peak = Mathf.Max(peak, st.h);
                time += Dt;
                Assert.IsTrue((ev & RiderEvents.Swiped) == 0);
            }
            Assert.AreEqual(1.29f, peak, 0.05f);
            Assert.AreEqual(0.61f, time, 0.03f);
            Assert.AreEqual(LandingKind.Clean, land.kind);
            Assert.AreEqual(0f, st.flipAutoRemaining);
        }

        [Test]
        public void HoldSpinRateAndAirSwipe()
        {
            var st = Grounded();
            RiderPhysics.Launch(ref st, 15f);
            var f = TestUtil.Straight();
            ph.Step(ref st, new RiderInput { touching = true, touchBegan = true }, f, 20f, Dt, true, out _);
            float a0 = st.flipAngle;
            var hold = new RiderInput { touching = true, hold = true };
            for (int i = 0; i < 60; i++) ph.Step(ref st, hold, f, 20f, Dt, true, out _);
            Assert.AreEqual(300f, st.flipAngle - a0, 2f);

            var s2 = Grounded();
            RiderPhysics.Launch(ref s2, 15f);
            var ev = ph.Step(ref s2, new RiderInput { swipeVertical = true, swipeUp = false }, f, 20f, Dt, true, out _);
            Assert.IsTrue((ev & RiderEvents.Swiped) != 0);
            Assert.AreEqual(360f, s2.flipAutoRemaining + s2.flipAngle, 1e-3f);
        }

        [Test]
        public void ReleaseAssistCompletesFlip()
        {
            var st = Grounded();
            RiderPhysics.Launch(ref st, 15f);
            var f = TestUtil.Straight();
            ph.Step(ref st, new RiderInput { touching = true, touchBegan = true }, f, 20f, Dt, true, out _);
            var hold = new RiderInput { touching = true, hold = true };
            while (st.flipAngle < 290f) ph.Step(ref st, hold, f, 20f, Dt, true, out _);
            ph.Step(ref st, new RiderInput { touchEnded = true }, f, 20f, Dt, true, out _);
            Assert.AreEqual(360f, st.flipAngle + st.flipAutoRemaining, 1e-2f);
        }

        [Test]
        public void GroundTouchDoesNotSpinInAir()
        {
            var st = Grounded();
            var f = TestUtil.Straight();
            ph.Step(ref st, new RiderInput { touching = true, touchBegan = true }, f, 20f, Dt, true, out _);
            RiderPhysics.Launch(ref st, 15f);
            var hold = new RiderInput { touching = true, hold = true };
            for (int i = 0; i < 30; i++) ph.Step(ref st, hold, f, 20f, Dt, true, out _);
            Assert.AreEqual(0f, st.flipAngle);
        }

        [Test]
        public void TumbleReturnsTrueOnceAndDoesNotMove()
        {
            var st = Grounded(); st.theta = 12f;
            Assert.IsTrue(RiderPhysics.TryEnterCrash(ref st));
            float s = st.s, th = st.theta, h = st.h;
            int trues = 0; float acc = 0f;
            for (int i = 0; i < 200; i++) { if (RiderPhysics.TickTumble(ref st, 0.01f)) { trues++; Assert.AreEqual(0.8f, acc + 0.01f, 0.011f); } acc += 0.01f; }
            Assert.AreEqual(1, trues);
            Assert.AreEqual(s, st.s); Assert.AreEqual(th, st.theta); Assert.AreEqual(h, st.h);
        }

        [Test]
        public void SecondCrashAfterReviveTumblesAgain()
        {
            var st = Grounded();
            var session = new SurfTour.Core.RunSession("sand", 1);
            var rev = new ReviveService(t.revive);
            Assert.IsTrue(RiderPhysics.TryEnterCrash(ref st));
            Assert.IsFalse(RiderPhysics.TryEnterCrash(ref st), "same-frame second crash is gated");
            int trues = 0;
            for (int i = 0; i < 100; i++) if (RiderPhysics.TickTumble(ref st, 0.01f)) trues++;
            Assert.AreEqual(1, trues);
            session.crashS = st.s;
            rev.Apply(ref st, session, 20f, out _, out _);
            Assert.IsTrue(RiderPhysics.TryEnterCrash(ref st));
            trues = 0;
            for (int i = 0; i < 100; i++) if (RiderPhysics.TickTumble(ref st, 0.01f)) trues++;
            Assert.AreEqual(1, trues);
        }
    }

    public class LandingEvaluatorTests
    {
        [Test]
        public void Cases()
        {
            Assert.AreEqual(LandingKind.Clean, LandingEvaluator.Evaluate(0f).kind);
            var a = LandingEvaluator.Evaluate(350f); Assert.AreEqual(LandingKind.Success, a.kind); Assert.AreEqual(1, a.flips); Assert.IsTrue(a.perfect);
            var b = LandingEvaluator.Evaluate(320f); Assert.AreEqual(LandingKind.Success, b.kind); Assert.IsFalse(b.perfect);
            Assert.AreEqual(LandingKind.Crash, LandingEvaluator.Evaluate(300f).kind);
            var c = LandingEvaluator.Evaluate(730f); Assert.AreEqual(2, c.flips); Assert.IsTrue(c.perfect);
            var d = LandingEvaluator.Evaluate(710f); Assert.AreEqual(2, d.flips); Assert.IsTrue(d.perfect);
            Assert.AreEqual(LandingKind.Crash, LandingEvaluator.Evaluate(180f).kind);
        }
    }

    public class CollisionSystemTests
    {
        GameTuning t; CollisionSystem cs;
        TrackObjectRing obs, coins, ramps;

        [SetUp]
        public void Setup()
        {
            t = TestUtil.Tuning(); cs = new CollisionSystem(t);
            obs = new TrackObjectRing(16); coins = new TrackObjectRing(16); ramps = new TrackObjectRing(16);
        }

        static RiderState At(float sPrev, float s, float theta = 0f, float h = 0f)
        {
            var st = RiderState.Parked(s); st.sPrev = sPrev; st.theta = theta; st.h = h; st.grounded = h <= 0f;
            return st;
        }

        [Test]
        public void SweptHitAtSpeed()
        {
            obs.Insert(TrackObject.Make(ObjKind.Cactus, 0, 2, 101f, 0f, 0f));
            var hits = new CollisionHits(); hits.Clear();
            cs.Query(At(100f, 102f), obs, coins, ramps, ref hits);   // 40 m/s × 1/20 s
            Assert.IsTrue(hits.obstacleHit);
        }

        [Test]
        public void BlockClearanceAndInvulnerability()
        {
            obs.Insert(TrackObject.Make(ObjKind.StoneBlock, 0, 2, 100f, 0f, 0f));
            var hits = new CollisionHits(); hits.Clear();
            cs.Query(At(99.8f, 100.1f, 0f, 1.1f), obs, coins, ramps, ref hits);
            Assert.IsFalse(hits.obstacleHit);
            hits.Clear();
            cs.Query(At(99.8f, 100.1f, 0f, 0.9f), obs, coins, ramps, ref hits);
            Assert.IsTrue(hits.obstacleHit);
            hits.Clear();
            var inv = At(99.8f, 100.1f); inv.invulnTimer = 1f;
            cs.Query(inv, obs, coins, ramps, ref hits);
            Assert.IsFalse(hits.obstacleHit);
        }

        [Test]
        public void OtherLaneNoHit()
        {
            obs.Insert(TrackObject.Make(ObjKind.Cactus, 0, 3, 100f, 25f, 0f));
            var hits = new CollisionHits(); hits.Clear();
            cs.Query(At(99.8f, 100.1f, 0f), obs, coins, ramps, ref hits);
            Assert.IsFalse(hits.obstacleHit);
        }

        [Test]
        public void CoinVerticalToleranceAndMaxFour()
        {
            for (int i = 0; i < 6; i++) coins.Insert(TrackObject.Make(ObjKind.Coin, 0, 2, 100f + i * 0.1f, 0f, 0.6f));
            coins.Insert(TrackObject.Make(ObjKind.Coin, 0, 2, 100f, 0f, 3f));
            var hits = new CollisionHits(); hits.Clear();
            cs.Query(At(99.9f, 100.2f), obs, coins, ramps, ref hits);
            Assert.AreEqual(4, hits.coinCount);
        }

        [Test]
        public void RampFrontEdgeLaunchesOnce()
        {
            ramps.Insert(TrackObject.Make(ObjKind.Ramp, 1, 2, 103f, 0f, 0f));
            var hits = new CollisionHits(); hits.Clear();
            cs.Query(At(99.8f, 100.1f), obs, coins, ramps, ref hits);
            Assert.IsTrue(hits.rampHit);
            Assert.AreEqual(t.rider.rampVelBig, hits.rampVh);
            hits.Clear();
            cs.Query(At(100.1f, 100.4f), obs, coins, ramps, ref hits);
            Assert.IsFalse(hits.rampHit);
        }

        [Test]
        public void QueryIsPure()
        {
            obs.Insert(TrackObject.Make(ObjKind.Cactus, 0, 2, 100f, 0f, 0f));
            coins.Insert(TrackObject.Make(ObjKind.Coin, 0, 2, 100f, 0f, 0.6f));
            var hits = new CollisionHits(); hits.Clear();
            cs.Query(At(99.8f, 100.1f), obs, coins, ramps, ref hits);
            Assert.AreEqual(1, obs.Count); Assert.AreEqual(1, coins.Count);
            Assert.IsTrue(obs.AtLogical(0).active); Assert.IsTrue(coins.AtLogical(0).active);
        }

        [Test]
        public void RewindRearmsCoin()
        {
            coins.Insert(TrackObject.Make(ObjKind.Coin, 0, 2, 95f, 0f, 0.6f));
            coins.Insert(TrackObject.Make(ObjKind.Coin, 0, 2, 130f, 0f, 0.6f));
            coins.AdvanceHead(CollisionSystem.HeadMin(120f));
            Assert.AreEqual(1, coins.Head);
            coins.RewindHead(CollisionSystem.HeadMin(90f));
            var hits = new CollisionHits(); hits.Clear();
            cs.Query(At(94.8f, 95.1f), null, coins, null, ref hits);
            Assert.AreEqual(1, hits.coinCount);
        }

        [Test]
        public void OutOfOrderInsertStaysSorted()
        {
            coins.Insert(TrackObject.Make(ObjKind.Coin, 0, 2, 100f, 0f, 0.6f));
            coins.Insert(TrackObject.Make(ObjKind.Coin, 0, 2, 120f, 0f, 0.6f));
            coins.Insert(TrackObject.Make(ObjKind.Coin, 0, 2, 110f, 0f, 0.6f));
            Assert.IsTrue(coins.IsSorted());
        }
    }
}
