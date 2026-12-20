using System.Collections.Generic;
using SurfTour.Config;
using SurfTour.Core;
using UnityEngine;

namespace SurfTour.Gameplay
{
    public struct RampRecord
    {
        public bool valid;
        public float s;
        public bool big;
        public int lane;
    }

    /// <summary>Planner cursor carried across chunks (design 6.3).</summary>
    public struct PlannerState
    {
        public float nextRowS;
        public float lastRowS;
        public int prevFreeLane;
        public float nextRampS;
        public bool nextRampBig;
        public int nextRampLane;      // -1 until decided
        public RampRecord ramp0;      // newest placed
        public RampRecord ramp1;      // previous placed
    }

    /// <summary>Deterministic spawn plan per chunk: ramps, obstacle rows and coins (design 6.3).</summary>
    public sealed class SpawnPlanner
    {
        readonly GameTuning t;
        readonly DifficultyCurve diff;
        readonly int[] scratch = new int[5];

        public SpawnPlanner(GameTuning t, DifficultyCurve diff) { this.t = t; this.diff = diff; }

        public float LaneAngle(int lane) => t.spawn.laneAngles[lane];

        public PlannerState CreateState(float runStartS, System.Random rng)
        {
            var ps = new PlannerState();
            ps.nextRowS = runStartS + t.difficulty.safeStart + 1f;
            ps.lastRowS = runStartS;
            ps.prevFreeLane = 2;
            ps.nextRampS = runStartS + t.difficulty.rampsFrom + rng.Range(0f, 40f);
            ps.nextRampBig = rng.NextDouble() < diff.BigRampChance(ps.nextRampS - runStartS);
            ps.nextRampLane = -1;
            return ps;
        }

        public float AirTime(bool big) => 2f * (big ? t.rider.rampVelBig : t.rider.rampVelSmall) / t.rider.gravity;

        public float LandEnd(float rampS, bool big, float d)
        {
            float front = rampS - t.spawn.rampHalfLength;
            return front + (diff.BaseSpeed(d) + t.rider.boostMax) * AirTime(big) + t.spawn.rampLandingMargin;
        }

        public bool InLandingZone(float s, float rampS, bool big, float runStartS)
        {
            float back = rampS + t.spawn.rampHalfLength;
            return s > back && s <= LandEnd(rampS, big, rampS - runStartS);
        }

        public bool InApproachZone(float s, float rampS)
        {
            float front = rampS - t.spawn.rampHalfLength;
            float back = rampS + t.spawn.rampHalfLength;
            return s >= front - t.spawn.rampApproachClear && s <= back;
        }

        bool InAnyLandingZone(float s, in PlannerState ps, float runStartS)
        {
            if (ps.ramp0.valid && InLandingZone(s, ps.ramp0.s, ps.ramp0.big, runStartS)) return true;
            if (ps.ramp1.valid && InLandingZone(s, ps.ramp1.s, ps.ramp1.big, runStartS)) return true;
            return InLandingZone(s, ps.nextRampS, ps.nextRampBig, runStartS);
        }

        bool InRampFootprint(float s, int lane, in PlannerState ps)
        {
            float hl = t.spawn.rampHalfLength;
            if (ps.ramp0.valid && ps.ramp0.lane == lane && s >= ps.ramp0.s - hl && s <= ps.ramp0.s + hl) return true;
            if (ps.ramp1.valid && ps.ramp1.lane == lane && s >= ps.ramp1.s - hl && s <= ps.ramp1.s + hl) return true;
            // the next ramp's lane may not be decided yet, so keep its footprint clear in every lane
            if ((ps.nextRampLane < 0 || ps.nextRampLane == lane) && s >= ps.nextRampS - hl && s <= ps.nextRampS + hl) return true;
            return false;
        }

        int MaxShiftLanes(float gap, float d)
        {
            float v = diff.BaseSpeed(d) + t.rider.boostMax;
            float lanes = t.rider.maxLateralRate * (gap / v) * 0.6f / 25f;
            return Mathf.Clamp(Mathf.FloorToInt(lanes), 1, 4);
        }

        public int MaxShiftLanesFor(float gap, float d) => MaxShiftLanes(gap, d);

        public void PlanChunk(int chunkIndex, float chunkStartS, float chunkLength, float runStartS, System.Random rng,
                              ref PlannerState ps, List<TrackObject> output)
        {
            output.Clear();
            float chunkEnd = chunkStartS + chunkLength;
            var sp = t.spawn;

            // Ramps first.
            while (ps.nextRampS < chunkEnd)
            {
                float rampS = ps.nextRampS;
                float d = rampS - runStartS;
                bool big = ps.nextRampBig;
                int lane = ps.nextRampLane >= 0 ? ps.nextRampLane : Mathf.Clamp(ps.prevFreeLane, 1, 3);
                output.Add(TrackObject.Make(ObjKind.Ramp, big ? 1 : 0, lane, rampS, LaneAngle(lane), 0f));

                float vh0 = big ? t.rider.rampVelBig : t.rider.rampVelSmall;
                float v = diff.BaseSpeed(d);
                float total = 2f * vh0 / t.rider.gravity;
                int n = sp.coinArcCount;
                for (int j = 0; j < n; j++)
                {
                    float tj = (j + 1) / (float)(n + 1) * total;
                    float sj = (rampS - sp.rampHalfLength) + v * tj;
                    float hj = 0.05f + vh0 * tj - 0.5f * t.rider.gravity * tj * tj;
                    var c = TrackObject.Make(ObjKind.Coin, 0, lane, sj, LaneAngle(lane), hj);
                    output.Add(c);
                }

                ps.ramp1 = ps.ramp0;
                ps.ramp0 = new RampRecord { valid = true, s = rampS, big = big, lane = lane };
                ps.nextRampS += diff.RampGap(d) * rng.Range(0.85f, 1.15f);
                ps.nextRampBig = rng.NextDouble() < diff.BigRampChance(ps.nextRampS - runStartS);
                ps.nextRampLane = -1;
            }

            // Obstacle rows (and their coin lines).
            while (ps.nextRowS < chunkEnd)
            {
                float rowS = ps.nextRowS + rng.Range(-1f, 1f);
                float d = rowS - runStartS;
                bool skip = d < t.difficulty.safeStart || InAnyLandingZone(rowS, ps, runStartS);
                int forcedLane = -1;
                if (!skip)
                {
                    if (ps.ramp0.valid && InApproachZone(rowS, ps.ramp0.s)) forcedLane = ps.ramp0.lane;
                    else if (ps.ramp1.valid && InApproachZone(rowS, ps.ramp1.s)) forcedLane = ps.ramp1.lane;
                    else if (InApproachZone(rowS, ps.nextRampS))
                    {
                        if (ps.nextRampLane < 0) ps.nextRampLane = Mathf.Clamp(ps.prevFreeLane, 1, 3);
                        forcedLane = ps.nextRampLane;
                    }
                }

                int free = ps.prevFreeLane;
                if (!skip)
                {
                    int count = rng.Next(1, diff.MaxObstaclesPerRow(d) + 1);
                    int maxShift = MaxShiftLanes(rowS - ps.lastRowS, d);
                    free = Mathf.Clamp(ps.prevFreeLane + rng.Next(-maxShift, maxShift + 1), 0, 4);
                    int nc = 0;
                    for (int l = 0; l < 5; l++) if (l != free && l != forcedLane) scratch[nc++] = l;
                    count = Mathf.Min(count, nc - 1);
                    bool pillarUsed = false;
                    for (int b = 0; b < count; b++)
                    {
                        int pick = rng.Next(b, nc);
                        int tmp = scratch[b]; scratch[b] = scratch[pick]; scratch[pick] = tmp;
                        int lane = scratch[b];
                        ObjKind kind;
                        if (rng.NextDouble() < sp.stoneBlockChance) kind = ObjKind.StoneBlock;
                        else if (!pillarUsed && diff.PillarsAllowed(d) && rng.NextDouble() < sp.pillarChance) { kind = ObjKind.Pillar; pillarUsed = true; }
                        else kind = ObjKind.Cactus;
                        output.Add(TrackObject.Make(kind, 0, lane, rowS, LaneAngle(lane), 0f));
                    }
                    ps.prevFreeLane = free;
                    ps.lastRowS = rowS;
                }

                ps.nextRowS += diff.RowGap(d) * rng.Range(0.8f, 1.2f);

                if (!skip)
                {
                    double chance = rng.NextDouble();
                    int want = rng.Next(sp.coinLineMin, sp.coinLineMax + 1);
                    if (chance < sp.coinLineChance)
                    {
                        float lineStart = rowS + 4f;
                        int maxCount = Mathf.FloorToInt((ps.nextRowS - 1f - 0.8f - 3f - lineStart) / sp.coinSpacing) + 1;
                        int n = Mathf.Min(want, maxCount);
                        if (n >= 3)
                        {
                            for (int j = 0; j < n; j++)
                            {
                                float cs = lineStart + j * sp.coinSpacing;
                                if (SameLaneObstacleNear(output, free, cs, 3f)) continue;
                                if (InAnyLandingZone(cs, ps, runStartS)) continue;
                                if (InRampFootprint(cs, free, ps)) continue;
                                var c = TrackObject.Make(ObjKind.Coin, 0, free, cs, LaneAngle(free), sp.coinHeight);
                                c.lineCoin = true;
                                output.Add(c);
                            }
                        }
                    }
                }
            }

            // Insertion sort by s (no allocation).
            for (int i = 1; i < output.Count; i++)
            {
                var x = output[i];
                int j = i - 1;
                while (j >= 0 && output[j].s > x.s) { output[j + 1] = output[j]; j--; }
                output[j + 1] = x;
            }
        }

        static bool SameLaneObstacleNear(List<TrackObject> list, int lane, float s, float dist)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i];
                if (o.IsObstacle && o.lane == lane && Mathf.Abs(o.s - s) < dist) return true;
            }
            return false;
        }
    }
}
