using NUnit.Framework;
using SurfTour.Config;
using SurfTour.Core;

namespace SurfTour.Tests
{
    public class GameStateMachineTests
    {
        static readonly GameState[] All =
            { GameState.Boot, GameState.Menu, GameState.Playing, GameState.Paused, GameState.Crashed, GameState.ReviveOffer, GameState.GameOver };

        static GameStateMachine At(GameState s)
        {
            // Walk a legal path to the requested state.
            var m = new GameStateMachine(false);
            switch (s)
            {
                case GameState.Boot: break;
                case GameState.Menu: m.TryTransition(GameState.Menu); break;
                case GameState.Playing: m.TryTransition(GameState.Menu); m.TryTransition(GameState.Playing); break;
                case GameState.Paused: m.TryTransition(GameState.Menu); m.TryTransition(GameState.Playing); m.TryTransition(GameState.Paused); break;
                case GameState.Crashed: m.TryTransition(GameState.Menu); m.TryTransition(GameState.Playing); m.TryTransition(GameState.Crashed); break;
                case GameState.ReviveOffer: m.TryTransition(GameState.Menu); m.TryTransition(GameState.Playing); m.TryTransition(GameState.Crashed); m.TryTransition(GameState.ReviveOffer); break;
                case GameState.GameOver: m.TryTransition(GameState.Menu); m.TryTransition(GameState.Playing); m.TryTransition(GameState.Crashed); m.TryTransition(GameState.GameOver); break;
            }
            Assert.AreEqual(s, m.State);
            return m;
        }

        [Test]
        public void OnlyTableTransitionsSucceed()
        {
            int legal = 0, illegal = 0;
            foreach (var from in All)
                foreach (var to in All)
                {
                    var m = At(from);
                    bool ok = m.TryTransition(to);
                    Assert.AreEqual(GameStateMachine.IsLegal(from, to), ok, from + "->" + to);
                    if (ok) { legal++; Assert.AreEqual(to, m.State); }
                    else { illegal++; Assert.AreEqual(from, m.State); }
                }
            Assert.AreEqual(12, legal);
            Assert.AreEqual(37, illegal);
        }

        [Test]
        public void ExpectedPairsAreLegal()
        {
            Assert.IsTrue(GameStateMachine.IsLegal(GameState.Paused, GameState.Playing));
            Assert.IsTrue(GameStateMachine.IsLegal(GameState.GameOver, GameState.Menu));
            Assert.IsFalse(GameStateMachine.IsLegal(GameState.Crashed, GameState.Crashed));
            Assert.IsFalse(GameStateMachine.IsLegal(GameState.Menu, GameState.GameOver));
        }
    }

    public class TickPolicyTests
    {
        [Test]
        public void TableRows()
        {
            var p = TickPolicy.For(GameState.Playing);
            Assert.IsTrue(p.feedGestures); Assert.AreEqual(RiderTick.Physics, p.rider); Assert.IsTrue(p.trackGenerate);
            Assert.AreEqual(SpawnTick.DespawnAndSpin, p.spawn); Assert.AreEqual(CameraTick.Chase, p.camera);

            var m = TickPolicy.For(GameState.Menu);
            Assert.IsFalse(m.feedGestures); Assert.AreEqual(RiderTick.Idle, m.rider); Assert.IsFalse(m.trackGenerate);
            Assert.AreEqual(SpawnTick.SpinOnly, m.spawn); Assert.AreEqual(CameraTick.MenuOrbit, m.camera);

            var c = TickPolicy.For(GameState.Crashed);
            Assert.IsFalse(c.feedGestures); Assert.AreEqual(RiderTick.Tumble, c.rider); Assert.IsFalse(c.trackGenerate);
            Assert.AreEqual(CameraTick.ChaseShake, c.camera);

            foreach (var s in new[] { GameState.Boot, GameState.Paused, GameState.ReviveOffer, GameState.GameOver })
            {
                var q = TickPolicy.For(s);
                Assert.IsFalse(q.feedGestures, s.ToString()); Assert.AreEqual(RiderTick.None, q.rider, s.ToString());
                Assert.IsFalse(q.trackGenerate); Assert.AreEqual(SpawnTick.None, q.spawn); Assert.AreEqual(CameraTick.None, q.camera);
            }
        }

        [Test]
        public void OnlyPlayingFeedsGesturesAndPhysics()
        {
            foreach (GameState s in System.Enum.GetValues(typeof(GameState)))
            {
                var p = TickPolicy.For(s);
                Assert.AreEqual(s == GameState.Playing, p.feedGestures);
                Assert.AreEqual(s == GameState.Playing, p.rider == RiderTick.Physics);
            }
        }
    }

    public class TimeControllerTests
    {
        [Test]
        public void AdReviveOrderEndsAtScaleOne()
        {
            var t = new TimeController(false);
            t.SetStateScale(0f);
            t.PushAdPause();
            Assert.AreEqual(0f, t.EffectiveScale); Assert.IsTrue(t.AudioPaused);
            t.PopAdPause();
            Assert.AreEqual(0f, t.EffectiveScale); Assert.IsFalse(t.AudioPaused);
            t.SetStateScale(1f);
            Assert.AreEqual(1f, t.EffectiveScale);
        }

        [Test]
        public void PushPopNestingAndUnderflow()
        {
            var t = new TimeController(false);
            t.PushAdPause(); t.PushAdPause();
            t.PopAdPause();
            Assert.AreEqual(0f, t.EffectiveScale);
            t.PopAdPause();
            Assert.AreEqual(1f, t.EffectiveScale); Assert.IsFalse(t.AudioPaused);
            t.PopAdPause();
            Assert.AreEqual(1f, t.EffectiveScale);
            t.PushAdPause();
            Assert.AreEqual(0f, t.EffectiveScale);
        }
    }

    public class WorldCatalogTests
    {
        [Test]
        public void FourWorldsOnlySandPlayable()
        {
            Assert.AreEqual(4, WorldCatalog.Count);
            Assert.IsTrue(WorldCatalog.CanStart("sand"));
            Assert.IsFalse(WorldCatalog.CanStart("lava"));
            Assert.IsFalse(WorldCatalog.CanStart("jungle"));
            Assert.IsFalse(WorldCatalog.CanStart("neon"));
            Assert.IsFalse(WorldCatalog.CanStart("SAND"));
            Assert.IsFalse(WorldCatalog.CanStart("unknown"));
            Assert.IsFalse(WorldCatalog.CanStart(null));
            Assert.IsFalse(WorldCatalog.CanStart(""));
        }
    }

    public class GestureRecognizerTests
    {
        const float W = 1000f, H = 2000f;
        GestureRecognizer G() => new GestureRecognizer(TestUtil.Tuning().input);

        [Test]
        public void SwipeUpFiresOnce()
        {
            var g = G();
            var r = g.Feed(true, new UnityEngine.Vector2(500, 500), false, 0f, W, H);
            Assert.IsTrue(r.touchBegan);
            r = g.Feed(true, new UnityEngine.Vector2(505, 700), false, 0.1f, W, H);
            Assert.IsTrue(r.swipeUp); Assert.IsTrue(r.swipeVertical);
            r = g.Feed(true, new UnityEngine.Vector2(505, 900), false, 0.15f, W, H);
            Assert.IsFalse(r.swipeVertical);
        }

        [Test]
        public void SlowDragAndDiagonalDoNotSwipe()
        {
            var g = G();
            g.Feed(true, new UnityEngine.Vector2(500, 500), false, 0f, W, H);
            var r = g.Feed(true, new UnityEngine.Vector2(500, 700), false, 0.5f, W, H);
            Assert.IsFalse(r.swipeVertical);

            g = G();
            g.Feed(true, new UnityEngine.Vector2(500, 500), false, 0f, W, H);
            r = g.Feed(true, new UnityEngine.Vector2(650, 650), false, 0.1f, W, H);
            Assert.IsFalse(r.swipeVertical);
        }

        [Test]
        public void HoldAfterThreshold()
        {
            var g = G();
            g.Feed(true, new UnityEngine.Vector2(500, 500), false, 0f, W, H);
            Assert.IsFalse(g.Feed(true, new UnityEngine.Vector2(500, 500), false, 0.05f, W, H).hold);
            Assert.IsTrue(g.Feed(true, new UnityEngine.Vector2(500, 500), false, 0.13f, W, H).hold);
        }

        [Test]
        public void TouchOverUIIgnored()
        {
            var g = G();
            var r = g.Feed(true, new UnityEngine.Vector2(500, 500), true, 0f, W, H);
            Assert.IsFalse(r.touchBegan); Assert.IsFalse(r.touching);
            r = g.Feed(true, new UnityEngine.Vector2(900, 900), true, 0.1f, W, H);
            Assert.AreEqual(0f, r.dragDeltaX); Assert.IsFalse(r.swipeVertical);
            r = g.Feed(false, UnityEngine.Vector2.zero, false, 0.2f, W, H);
            Assert.IsFalse(r.touchEnded);
        }

        [Test]
        public void CancelGivesOneTouchEnded()
        {
            var g = G();
            g.Feed(true, new UnityEngine.Vector2(500, 500), false, 0f, W, H);
            var r = g.Feed(false, new UnityEngine.Vector2(500, 500), false, 0.05f, W, H);
            Assert.IsTrue(r.touchEnded); Assert.IsFalse(r.swipeVertical);
            r = g.Feed(false, new UnityEngine.Vector2(500, 500), false, 0.1f, W, H);
            Assert.IsFalse(r.touchEnded);
        }

        [Test]
        public void ResetWithFingerDownIgnoresThatTouch()
        {
            var g = G();
            g.Reset(true);
            var r = g.Feed(true, new UnityEngine.Vector2(0, 500), false, 0f, W, H);
            Assert.AreEqual(0f, r.dragDeltaX); Assert.IsFalse(r.touchBegan);
            r = g.Feed(true, new UnityEngine.Vector2(900, 500), false, 0.2f, W, H);
            Assert.AreEqual(0f, r.dragDeltaX); Assert.IsFalse(r.swipeVertical); Assert.IsFalse(r.hold);
            r = g.Feed(false, UnityEngine.Vector2.zero, false, 0.3f, W, H);
            Assert.IsFalse(r.touchEnded);
            r = g.Feed(true, new UnityEngine.Vector2(100, 100), false, 0.4f, W, H);
            Assert.IsTrue(r.touchBegan);
            r = g.Feed(true, new UnityEngine.Vector2(200, 100), false, 0.45f, W, H);
            Assert.AreEqual(0.1f, r.dragDeltaX, 1e-4f);
        }

        [Test]
        public void ResetWithoutFingerGivesFreshBegan()
        {
            var g = G();
            g.Feed(true, new UnityEngine.Vector2(100, 100), false, 0f, W, H);
            g.Reset(false);
            var r = g.Feed(true, new UnityEngine.Vector2(800, 100), false, 0.1f, W, H);
            Assert.IsTrue(r.touchBegan); Assert.AreEqual(0f, r.dragDeltaX);
        }
    }
}
