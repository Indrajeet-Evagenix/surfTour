using System.Collections.Generic;
using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Gameplay.Visuals;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>Turns planned TrackObjects into pooled views and keeps the s-sorted rings (design 6.4).</summary>
    public sealed class SpawnManager : MonoBehaviour, IWorldShiftListener
    {
        public TrackObjectRing Obstacles { get; private set; }
        public TrackObjectRing Coins { get; private set; }
        public TrackObjectRing Ramps { get; private set; }

        ComponentPool cactus, stone, pillar, rampSmall, rampBig, coin;
        SpawnPlanner planner;
        PlannerState ps;
        System.Random rng = new System.Random(1);
        readonly List<TrackObject> output = new List<TrackObject>(192);
        TrackPath path;
        float radius;
        float runStartS;
        int chunkLength;
        bool planning;

        public SpawnPlanner Planner => planner;

        public void Init(GameTuning t, DifficultyCurve diff, VisualFactory vf, TrackPath trackPath)
        {
            planner = new SpawnPlanner(t, diff);
            path = trackPath;
            radius = t.track.pipeRadius;
            chunkLength = t.track.chunkLength;
            Obstacles = new TrackObjectRing(PoolSizes.ObstacleRing);
            Coins = new TrackObjectRing(PoolSizes.CoinRing);
            Ramps = new TrackObjectRing(PoolSizes.RampRing);
            cactus = new ComponentPool(VisualFactory.Cactus, vf.CreateTemplate(VisualFactory.Cactus), transform, PoolSizes.Cactus);
            stone = new ComponentPool(VisualFactory.StoneBlock, vf.CreateTemplate(VisualFactory.StoneBlock), transform, PoolSizes.StoneBlock);
            pillar = new ComponentPool(VisualFactory.Pillar, vf.CreateTemplate(VisualFactory.Pillar), transform, PoolSizes.Pillar);
            rampSmall = new ComponentPool(VisualFactory.RampSmall, vf.CreateTemplate(VisualFactory.RampSmall), transform, PoolSizes.RampSmall);
            rampBig = new ComponentPool(VisualFactory.RampBig, vf.CreateTemplate(VisualFactory.RampBig), transform, PoolSizes.RampBig);
            coin = new ComponentPool(VisualFactory.Coin, vf.CreateTemplate(VisualFactory.Coin), transform, PoolSizes.Coin);
        }

        ComponentPool PoolFor(in TrackObject o)
        {
            switch (o.kind)
            {
                case ObjKind.Cactus: return cactus;
                case ObjKind.StoneBlock: return stone;
                case ObjKind.Pillar: return pillar;
                case ObjKind.Ramp: return o.variant == 1 ? rampBig : rampSmall;
                default: return coin;
            }
        }

        TrackObjectRing RingFor(ObjKind k) => k == ObjKind.Coin ? Coins : k == ObjKind.Ramp ? Ramps : Obstacles;

        void ReleaseAll(TrackObjectRing ring)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                ref TrackObject o = ref ring.AtLogical(i);
                if (o.view != null) { PoolFor(o).Release(o.view.gameObject); o.view = null; }
            }
            ring.Clear();
        }

        /// <summary>Call before TrackManager.ResetForRun. forRun = false gives an empty idle track.</summary>
        public void ResetForRun(int seed, float runStart, bool forRun)
        {
            ReleaseAll(Obstacles); ReleaseAll(Coins); ReleaseAll(Ramps);
            runStartS = runStart;
            planning = forRun;
            rng = new System.Random(seed);
            ps = planner.CreateState(runStartS, rng);
        }

        public void OnChunkGenerated(int chunkIndex)
        {
            if (!planning) return;
            float cs = chunkIndex * chunkLength;
            planner.PlanChunk(chunkIndex, cs, chunkLength, runStartS, rng, ref ps, output);
            for (int i = 0; i < output.Count; i++)
            {
                var o = output[i];
                var ring = RingFor(o.kind);
                if (ring.Insert(o) < 0) GameLog.Warn("Track object ring full: " + o.kind);
            }
            PlacePending(Obstacles); PlacePending(Coins); PlacePending(Ramps);
        }

        void PlacePending(TrackObjectRing ring)
        {
            int start = Mathf.Max(0, ring.Count - 96);
            for (int i = start; i < ring.Count; i++)
            {
                ref TrackObject o = ref ring.AtLogical(i);
                if (!o.active || o.view != null || o.s > path.MaxIndex || o.s < path.MinIndex) continue;
                var go = PoolFor(o).Get();
                path.GetFrame(o.s, out TrackFrame f);
                Vector3 n = CrossSection.Normal(f, o.theta);
                Vector3 fwd = Vector3.ProjectOnPlane(f.fwd, n);
                go.transform.SetPositionAndRotation(CrossSection.Surface(f, o.theta, radius) + n * o.h, Quaternion.LookRotation(fwd, n));
                o.view = go.transform;
            }
        }

        public void Tick(SpawnTick mode, float riderS, float dt)
        {
            if (mode == SpawnTick.None) return;
            if (mode == SpawnTick.DespawnAndSpin)
            {
                float limit = riderS - 10f;
                DespawnBehind(Obstacles, limit); DespawnBehind(Coins, limit); DespawnBehind(Ramps, limit);
                PlacePending(Obstacles); PlacePending(Coins); PlacePending(Ramps);
            }
            float spin = 180f * dt;
            for (int i = 0; i < Coins.Count; i++)
            {
                var v = Coins.AtLogical(i).view;
                if (v != null) v.Rotate(0f, spin, 0f, Space.Self);
            }
        }

        void DespawnBehind(TrackObjectRing ring, float limit)
        {
            while (ring.Count > 0)
            {
                ref TrackObject o = ref ring.AtLogical(0);
                if (o.s >= limit) break;
                if (o.view != null) { PoolFor(o).Release(o.view.gameObject); o.view = null; }
                ring.PopFront();
            }
        }

        public void AdvanceHeads(float sPrev)
        {
            float m = CollisionSystem.HeadMin(sPrev);
            Obstacles.AdvanceHead(m); Coins.AdvanceHead(m); Ramps.AdvanceHead(m);
        }

        public void RewindHeads(float s)
        {
            float m = CollisionSystem.HeadMin(s);
            Obstacles.RewindHead(m); Coins.RewindHead(m); Ramps.RewindHead(m);
        }

        public void DespawnCoin(int slot)
        {
            ref TrackObject o = ref Coins.AtSlot(slot);
            if (!o.active) return;
            o.active = false;
            if (o.view != null) { coin.Release(o.view.gameObject); o.view = null; }
        }

        public void ClearObstacles(float s0, float s1)
        {
            for (int i = 0; i < Obstacles.Count; i++)
            {
                ref TrackObject o = ref Obstacles.AtLogical(i);
                if (o.s < s0) continue;
                if (o.s > s1) break;
                if (!o.active) continue;
                o.active = false;
                if (o.view != null) { PoolFor(o).Release(o.view.gameObject); o.view = null; }
            }
        }

        public void OnWorldShift(Vector3 delta)
        {
            Shift(Obstacles, delta); Shift(Coins, delta); Shift(Ramps, delta);
        }

        static void Shift(TrackObjectRing ring, Vector3 delta)
        {
            for (int i = 0; i < ring.Count; i++)
            {
                var v = ring.AtLogical(i).view;
                if (v != null) v.position += delta;
            }
        }
    }
}
