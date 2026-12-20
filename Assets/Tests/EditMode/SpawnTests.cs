using System.Collections.Generic;
using NUnit.Framework;
using SurfTour.Config;
using SurfTour.Gameplay;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Tests
{
    public class SpawnPlannerTests
    {
        const float RunStart = 6f;
        const float Length = 10000f;

        struct Plan
        {
            public List<TrackObject> all;
            public List<float> rowS;
        }

        static Plan Build(GameTuning t, int seed)
        {
            var diff = new DifficultyCurve(t.difficulty);
            var planner = new SpawnPlanner(t, diff);
            var rng = new System.Random(seed);
            var ps = planner.CreateState(RunStart, rng);
            var output = new List<TrackObject>(256);
            var plan = new Plan { all = new List<TrackObject>(8192), rowS = new List<float>() };
            int chunks = Mathf.CeilToInt(Length / t.track.chunkLength);
            for (int c = 0; c < chunks; c++)
            {
                planner.PlanChunk(c, c * t.track.chunkLength, t.track.chunkLength, RunStart, rng, ref ps, output);
                for (int i = 1; i < output.Count; i++) Assert.LessOrEqual(output[i - 1].s, output[i].s, "chunk output sorted");
                plan.all.AddRange(output);
            }
            plan.all.Sort((a, b) => a.s.CompareTo(b.s));
            return plan;
        }

        static readonly int[] Seeds = { 1, 2, 3, 4, 5 };

        [Test]
        public void RowsLeaveFreeLanesAndRespectLimits()
        {
            var t = TestUtil.Tuning(); var diff = new DifficultyCurve(t.difficulty);
            foreach (int seed in Seeds)
            {
                var plan = Build(t, seed);
                var rows = new SortedDictionary<float, List<TrackObject>>();
                foreach (var o in plan.all)
                {
                    if (!o.IsObstacle) continue;
                    if (!rows.TryGetValue(o.s, out var l)) rows[o.s] = l = new List<TrackObject>();
                    l.Add(o);
                }
                foreach (var kv in rows)
                {
                    float d = kv.Key - RunStart;
                    Assert.GreaterOrEqual(d, 80f, "no obstacle within 80 m");
                    Assert.LessOrEqual(kv.Value.Count, 3);
                    Assert.LessOrEqual(kv.Value.Count, diff.MaxObstaclesPerRow(d));
                    Assert.LessOrEqual(5 - kv.Value.Count, 5);
                    Assert.GreaterOrEqual(5 - kv.Value.Count, 2, "at least 2 free lanes");
                    int pillars = 0;
                    foreach (var o in kv.Value)
                    {
                        if (o.kind == ObjKind.Pillar) { pillars++; Assert.GreaterOrEqual(d, 800f); }
                    }
                    Assert.LessOrEqual(pillars, 1);
                }
            }
        }

        [Test]
        public void FreeLaneReachable()
        {
            var t = TestUtil.Tuning(); var diff = new DifficultyCurve(t.difficulty);
            var planner = new SpawnPlanner(t, diff);
            foreach (int seed in Seeds)
            {
                var plan = Build(t, seed);
                var rows = new SortedDictionary<float, bool[]>();
                foreach (var o in plan.all)
                {
                    if (!o.IsObstacle) continue;
                    if (!rows.TryGetValue(o.s, out var b)) rows[o.s] = b = new bool[5];
                    b[o.lane] = true;
                }
                float prevS = -1f; bool[] prev = null;
                foreach (var kv in rows)
                {
                    if (prev != null)
                    {
                        int shift = planner.MaxShiftLanesFor(kv.Key - prevS, kv.Key - RunStart);
                        bool reachable = false;
                        for (int a = 0; a < 5 && !reachable; a++)
                        {
                            if (prev[a]) continue;
                            for (int b = 0; b < 5; b++)
                                if (!kv.Value[b] && Mathf.Abs(a - b) <= shift) { reachable = true; break; }
                        }
                        Assert.IsTrue(reachable, "free lane reachable at " + kv.Key);
                    }
                    prev = kv.Value; prevS = kv.Key;
                }
            }
        }

        [Test]
        public void RampZonesRespected()
        {
            var t = TestUtil.Tuning(); var diff = new DifficultyCurve(t.difficulty);
            var planner = new SpawnPlanner(t, diff);
            float hl = t.spawn.rampHalfLength;
            foreach (int seed in Seeds)
            {
                var plan = Build(t, seed);
                var ramps = plan.all.FindAll(o => o.kind == ObjKind.Ramp);
                Assert.Greater(ramps.Count, 20);
                foreach (var r in ramps)
                {
                    Assert.GreaterOrEqual(r.s - RunStart, 120f);
                    bool big = r.variant == 1;
                    foreach (var o in plan.all)
                    {
                        if (o.IsObstacle)
                        {
                            Assert.IsFalse(planner.InLandingZone(o.s, r.s, big, RunStart), "obstacle in landing zone");
                            if (o.lane == r.lane)
                                Assert.IsFalse(o.s >= r.s - hl - t.spawn.rampApproachClear && o.s <= r.s + hl, "obstacle in ramp lane approach");
                        }
                        else if (o.kind == ObjKind.Coin && o.lineCoin)
                        {
                            Assert.IsFalse(planner.InLandingZone(o.s, r.s, big, RunStart), "line coin in landing zone");
                            if (o.lane == r.lane) Assert.IsFalse(o.s >= r.s - hl && o.s <= r.s + hl, "line coin in ramp footprint");
                        }
                    }
                }
            }
        }

        [Test]
        public void LineCoinsClearOfObstaclesAndAtLeastThree()
        {
            var t = TestUtil.Tuning();
            foreach (int seed in Seeds)
            {
                var plan = Build(t, seed);
                var obstacles = plan.all.FindAll(o => o.IsObstacle);
                foreach (var c in plan.all)
                {
                    if (c.kind != ObjKind.Coin || !c.lineCoin) continue;
                    foreach (var o in obstacles)
                        if (o.lane == c.lane) Assert.GreaterOrEqual(Mathf.Abs(o.s - c.s), 3f, "line coin near same-lane obstacle");
                }
            }
        }

        [Test]
        public void ArcCoinsCollectableAtBaseSpeed()
        {
            var t = TestUtil.Tuning(); var diff = new DifficultyCurve(t.difficulty);
            var ph = new RiderPhysics(t);
            var plan = Build(t, 3);
            var f = TestUtil.Straight();
            foreach (var r in plan.all.FindAll(o => o.kind == ObjKind.Ramp))
            {
                float v = diff.BaseSpeed(r.s - RunStart);
                float vh = r.variant == 1 ? t.rider.rampVelBig : t.rider.rampVelSmall;
                var arc = plan.all.FindAll(o => o.kind == ObjKind.Coin && !o.lineCoin && o.lane == r.lane && o.s > r.s - 3f && o.s < r.s + 60f);
                var st = RiderState.Parked(r.s - 3f); st.speed = v;
                RiderPhysics.Launch(ref st, vh);
                st.h = 0.05f;
                int idx = 0;
                const float dt = 1f / 240f;
                for (int i = 0; i < 2000 && !st.grounded && idx < arc.Count; i++)
                {
                    float sBefore = st.s;
                    ph.Step(ref st, default, f, v, dt, true, out _);
                    st.speed = v;
                    while (idx < arc.Count && arc[idx].s <= st.s)
                    {
                        Assert.Less(Mathf.Abs(st.h - arc[idx].h), t.spawn.coinPickupVertical, "arc coin height");
                        idx++;
                    }
                    _ = sBefore;
                }
            }
        }

        [Test]
        public void PoolPeaksWithinSizes()
        {
            var t = TestUtil.Tuning();
            const float W = 370f;
            foreach (int seed in Seeds)
            {
                var plan = Build(t, seed);
                int[] peak = new int[6];
                var list = plan.all;
                for (float start = 0f; start < Length; start += 10f)
                {
                    int[] n = new int[6];
                    foreach (var o in list)
                    {
                        if (o.s < start || o.s >= start + W) continue;
                        int k = o.kind == ObjKind.Ramp ? (o.variant == 1 ? 5 : 3) : (int)o.kind;
                        n[k]++;
                    }
                    for (int k = 0; k < 6; k++) peak[k] = Mathf.Max(peak[k], n[k]);
                }
                Assert.LessOrEqual(peak[(int)ObjKind.Cactus], PoolSizes.Cactus);
                Assert.LessOrEqual(peak[(int)ObjKind.StoneBlock], PoolSizes.StoneBlock);
                Assert.LessOrEqual(peak[(int)ObjKind.Pillar], PoolSizes.Pillar);
                Assert.LessOrEqual(peak[3], PoolSizes.RampSmall);
                Assert.LessOrEqual(peak[5], PoolSizes.RampBig);
                Assert.LessOrEqual(peak[(int)ObjKind.Coin], PoolSizes.Coin);
            }
        }
    }

    public class PoolSizingTests
    {
        [Test]
        public void ConstantsCoverBounds()
        {
            var t = TestUtil.Tuning();
            float window = t.track.viewAhead + t.track.chunkLength + 10f;
            float minRow = t.difficulty.rowGapEnd * 0.8f;
            int rows = Mathf.FloorToInt(window / minRow) + 1 + 1;
            float minRamp = t.difficulty.rampGapEnd * 0.85f;
            int ramps = Mathf.FloorToInt(window / minRamp) + 1;
            int coins = rows * t.spawn.coinLineMax + 6 * t.spawn.coinArcCount;
            Assert.GreaterOrEqual(PoolSizes.Cactus, rows * 3);
            Assert.GreaterOrEqual(PoolSizes.StoneBlock, rows * 3);
            Assert.GreaterOrEqual(PoolSizes.Pillar, rows);
            Assert.GreaterOrEqual(PoolSizes.RampSmall, ramps);
            Assert.GreaterOrEqual(PoolSizes.RampBig, ramps);
            Assert.GreaterOrEqual(PoolSizes.Coin, coins);
            Assert.GreaterOrEqual(PoolSizes.ObstacleRing, rows * 3);
            Assert.GreaterOrEqual(PoolSizes.CoinRing, PoolSizes.Coin);
            Assert.GreaterOrEqual(PoolSizes.RampRing, PoolSizes.RampSmall + PoolSizes.RampBig);
            int chunks = Mathf.CeilToInt((t.track.viewAhead + t.track.keepBehind) / t.track.chunkLength) + 2;
            Assert.GreaterOrEqual(PoolSizes.TrackChunks, chunks);
        }
    }

    public class DifficultyCurveTests
    {
        [Test]
        public void TableValues()
        {
            var d = new DifficultyCurve(TestUtil.Tuning().difficulty);
            Assert.AreEqual(18f, d.BaseSpeed(0f), 1e-3f);
            Assert.AreEqual(22.667f, d.BaseSpeed(1000f), 1e-2f);
            Assert.AreEqual(32f, d.BaseSpeed(3000f), 1e-3f);
            Assert.AreEqual(36f, d.BaseSpeed(11000f), 1e-3f);
            Assert.AreEqual(40f, d.RowGap(0f), 1e-3f);
            Assert.AreEqual(18f, d.RowGap(3000f), 1e-3f);
            Assert.AreEqual(1, d.MaxObstaclesPerRow(0f));
            Assert.AreEqual(2, d.MaxObstaclesPerRow(400f));
            Assert.AreEqual(2, d.MaxObstaclesPerRow(1000f));
            Assert.AreEqual(3, d.MaxObstaclesPerRow(1500f));
            Assert.IsFalse(d.PillarsAllowed(799f)); Assert.IsTrue(d.PillarsAllowed(800f));
            Assert.AreEqual(140f, d.RampGap(0f), 1e-3f); Assert.AreEqual(110f, d.RampGap(3000f), 1e-3f);
            Assert.AreEqual(0.10f, d.BigRampChance(0f), 1e-4f); Assert.AreEqual(0.40f, d.BigRampChance(3000f), 1e-4f);
            Assert.AreEqual(0.5f, d.MaxYawRate(0f), 1e-4f); Assert.AreEqual(1.3f, d.MaxYawRate(11000f), 1e-4f);
            Assert.AreEqual(0.6f, d.CurveChance(1000f), 1e-3f);
        }
    }
}
