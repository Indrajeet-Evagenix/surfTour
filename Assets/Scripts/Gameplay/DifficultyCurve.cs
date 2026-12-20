using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>Every distance-dependent number (design 8). All methods take run distance in metres.</summary>
    public sealed class DifficultyCurve
    {
        readonly DifficultyTuning t;

        public DifficultyCurve(DifficultyTuning t) { this.t = t; }

        float U(float dist) => Mathf.Clamp01(dist / t.rampDistance);

        public float BaseSpeed(float dist)
        {
            float u = U(dist);
            return Mathf.Min(t.speedStart + t.speedRamp * u + Mathf.Max(0f, dist - t.rampDistance) * t.speedLatePerM, t.speedCap);
        }

        public float RowGap(float dist) => Mathf.Lerp(t.rowGapStart, t.rowGapEnd, U(dist));
        public int MaxObstaclesPerRow(float dist) => dist < t.oneObstacleUntil ? 1 : dist < t.twoObstaclesUntil ? 2 : 3;
        public bool PillarsAllowed(float dist) => dist >= t.pillarsFrom;
        public float RampGap(float dist) => Mathf.Lerp(t.rampGapStart, t.rampGapEnd, U(dist));
        public float BigRampChance(float dist) => Mathf.Lerp(t.bigRampStart, t.bigRampEnd, U(dist));
        public float MaxYawRate(float dist) => Mathf.Lerp(t.yawRateStart, t.yawRateEnd, U(dist));
        public float CurveChance(float dist) => Mathf.Lerp(t.curveChanceStart, t.curveChanceEnd, U(dist));
        public float SafeStart => t.safeStart;
        public float RampsFrom => t.rampsFrom;
    }
}
