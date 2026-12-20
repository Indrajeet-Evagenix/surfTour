using NUnit.Framework;
using SurfTour.Config;
using SurfTour.Gameplay;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Tests
{
    public class TrackGeneratorTests
    {
        static GameTuning HardTuning()
        {
            var t = TestUtil.Tuning();
            // difficulty at the 3000 m+ values everywhere so kMax = 1.3
            t.difficulty.yawRateStart = t.difficulty.yawRateEnd;
            t.difficulty.curveChanceStart = t.difficulty.curveChanceEnd;
            return t;
        }

        [Test]
        public void SameSeedSameSamples()
        {
            var t = HardTuning(); var d = new DifficultyCurve(t.difficulty);
            var a = new TrackGenerator(t.track, d); var b = new TrackGenerator(t.track, d);
            var pa = new TrackPath(); var pb = new TrackPath();
            a.Reset(42); b.Reset(42);
            for (int i = 0; i < 10; i++) { a.GenerateChunk(pa, i * 40); b.GenerateChunk(pb, i * 40); }
            for (int i = 0; i <= pa.MaxIndex; i++) Assert.AreEqual(pa.PositionAt(i), pb.PositionAt(i));
        }

        [Test]
        public void CorridorHeadingAndContinuity([Values(1, 2, 3, 4, 5)] int seed)
        {
            var t = HardTuning(); var d = new DifficultyCurve(t.difficulty);
            var g = new TrackGenerator(t.track, d); var p = new TrackPath();
            g.Reset(seed);
            float maxX = 0f, maxPsi = 0f;
            int samples = 0;
            float prevK = 0f;
            for (int c = 0; c < 2000; c++)
            {
                g.GenerateChunk(p, c * 40);
                for (int i = c * 40; i < c * 40 + 40; i++)
                {
                    float k = p.YawRateAt(i);
                    // a hard-clamp sample is written as exactly 0; skip transitions that involve one
                    if (k != 0f && prevK != 0f)
                        Assert.LessOrEqual(Mathf.Abs(k - prevK), 0.65f * 1.3f + 1e-4f, "yaw rate jump at " + i);
                    prevK = k;
                    samples++;
                }
                maxX = Mathf.Max(maxX, Mathf.Abs(g.UnshiftedX));
                maxPsi = Mathf.Max(maxPsi, Mathf.Abs(g.Heading));
            }
            Assert.LessOrEqual(maxX, 70f);
            Assert.LessOrEqual(maxPsi, 45f + 1e-3f);
            Assert.LessOrEqual(g.ClampEvents, 0.0001f * samples + 1);
        }

        [Test]
        public void FirstTwoChunksStraight()
        {
            var t = HardTuning(); var d = new DifficultyCurve(t.difficulty);
            var g = new TrackGenerator(t.track, d); var p = new TrackPath();
            g.Reset(7);
            g.GenerateChunk(p, 0); g.GenerateChunk(p, 40);
            for (int i = 0; i < 80; i++) Assert.AreEqual(0f, p.YawRateAt(i));
            Assert.AreEqual(0f, g.Heading);
        }

        [Test]
        public void RecoversFromOutsideCorridor()
        {
            var t = HardTuning(); var d = new DifficultyCurve(t.difficulty);
            var g = new TrackGenerator(t.track, d); var p = new TrackPath();
            g.Reset(3);
            g.GenerateChunk(p, 0); g.GenerateChunk(p, 40);
            g.SetStateForTest(-75f, -1.5f);
            bool back = false;
            for (int c = 2; c < 12; c++)
            {
                g.GenerateChunk(p, c * 40);
                if (Mathf.Abs(g.UnshiftedX) <= 45f) { back = true; break; }
            }
            Assert.IsTrue(back);
        }

        [Test]
        public void AlwaysDownhillOver200m()
        {
            var t = HardTuning(); var d = new DifficultyCurve(t.difficulty);
            var g = new TrackGenerator(t.track, d); var p = new TrackPath();
            g.Reset(11);
            for (int c = 0; c < 20; c++) g.GenerateChunk(p, c * 40);
            for (int s = p.MinIndex; s + 200 <= p.MaxIndex; s++)
                Assert.Less(p.PositionAt(s + 200).y, p.PositionAt(s).y);
        }

        [Test]
        public void ChunkSeamsMatchOnCurves()
        {
            var t = HardTuning(); var d = new DifficultyCurve(t.difficulty);
            var g = new TrackGenerator(t.track, d); var p = new TrackPath();
            var b = new TrackMeshBuilder(t.track);
            var lastRow = new Vector3[TrackMeshBuilder.ProfilePoints];
            var firstRow = new Vector3[TrackMeshBuilder.ProfilePoints];
            g.Reset(9);
            g.GenerateChunk(p, 0);
            for (int c = 1; c < 200; c++)
            {
                int seam = c * 40;
                b.RowPoints(p, seam, lastRow);        // computed while chunk c-1 is the newest
                g.GenerateChunk(p, seam);
                b.RowPoints(p, seam, firstRow);       // after chunk c overwrote the seam sample
                for (int k = 0; k < lastRow.Length; k++)
                    Assert.Less((lastRow[k] - firstRow[k]).magnitude, 1e-4f, "seam " + c);
            }
        }
    }

    public class TrackPathTests
    {
        static TrackPath Build(int chunks)
        {
            var t = TestUtil.Tuning();
            var g = new TrackGenerator(t.track, new DifficultyCurve(t.difficulty));
            var p = new TrackPath();
            g.Reset(5);
            for (int c = 0; c < chunks; c++) g.GenerateChunk(p, c * 40);
            return p;
        }

        [Test]
        public void RingWrapsBeyondCapacity()
        {
            var p = Build(60); // 2400 samples
            Assert.AreEqual(2400, p.MaxIndex);
            Assert.Greater(p.MinIndex, 0);
            Assert.LessOrEqual(p.MaxIndex - p.MinIndex + 1, TrackPath.Capacity);
            p.GetFrame(p.MaxIndex - 0.5f, out TrackFrame f);
            Assert.AreEqual(1f, f.fwd.magnitude, 1e-4f);
        }

        [Test]
        public void MidpointInterpolation()
        {
            var p = Build(3);
            p.GetFrame(10.5f, out TrackFrame f);
            Vector3 mid = (p.PositionAt(10) + p.PositionAt(11)) * 0.5f;
            Assert.Less((f.pos - mid).magnitude, 1e-4f);
        }

        [Test]
        public void OutOfRangeClamps()
        {
            var p = Build(3);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            p.GetFrame(-50f, out TrackFrame a);
            p.GetFrame(1e6f, out TrackFrame b);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            Assert.Less((a.pos - p.PositionAt(p.MinIndex)).magnitude, 1e-4f);
            Assert.Less((b.pos - p.PositionAt(p.MaxIndex)).magnitude, 1e-4f);
        }

        [Test]
        public void ShiftPreservesRelativeGeometry()
        {
            var p = Build(3);
            p.GetFrame(20f, out TrackFrame before);
            Vector3 d10 = p.PositionAt(30) - p.PositionAt(10);
            var delta = new Vector3(-1500, -20, -1400);
            p.Shift(delta);
            p.GetFrame(20f, out TrackFrame after);
            Assert.Less((after.pos - (before.pos + delta)).magnitude, 1e-3f);
            Assert.Less((after.fwd - before.fwd).magnitude, 1e-5f);
            Assert.Less(((p.PositionAt(30) - p.PositionAt(10)) - d10).magnitude, 1e-3f);
        }
    }

    public class CrossSectionTests
    {
        [Test]
        public void CentreAndWalls()
        {
            var f = TestUtil.Straight();
            Assert.Less((CrossSection.Surface(f, 0f, 7f) - f.pos).magnitude, 1e-5f);
            Assert.Less((CrossSection.Normal(f, 0f) - Vector3.up).magnitude, 1e-5f);
            var r = CrossSection.Surface(f, 90f, 7f);
            Assert.AreEqual(7f, r.x, 1e-4f); Assert.AreEqual(7f, r.y, 1e-4f);
            var l = CrossSection.Surface(f, -90f, 7f);
            Assert.AreEqual(-7f, l.x, 1e-4f); Assert.AreEqual(7f, l.y, 1e-4f);
        }

        [Test]
        public void NormalUnitAndPerpendicular()
        {
            var f = TestUtil.Straight();
            for (float th = -75f; th <= 75f; th += 5f)
            {
                var n = CrossSection.Normal(f, th);
                Assert.AreEqual(1f, n.magnitude, 1e-5f);
                Assert.AreEqual(0f, Vector3.Dot(n, f.fwd), 1e-5f);
            }
        }

        [Test]
        public void LateralMeters()
        {
            Assert.AreEqual(3.054f, CrossSection.LateralMeters(25f, 7f), 1e-3f);
        }
    }
}
