using SurfTour.Config;
using SurfTour.Gameplay;
using UnityEngine;

namespace SurfTour.Track
{
    /// <summary>
    /// Seeded centreline generator: chunk yaw rates, corridor bounding and bump height (design 4.1, 4.2, 28 finding 3).
    /// Each chunk writes samples chunkStart..chunkStart+L with true frames plus a lookahead position at +L+1.
    /// </summary>
    public sealed class TrackGenerator
    {
        readonly TrackTuning t;
        readonly DifficultyCurve diff;
        readonly float tanG;

        // State at the start sample of the next chunk (world space, shifted).
        float x, z, psi, kPrev;
        float xOffset;
        float groundOriginY, groundOriginZ;
        float phaseA, phaseB;
        System.Random rng = new System.Random(1);
        int nextChunk;

        public int ClampEvents;
        public int FallbackEvents;

        static readonly float[] CandFactor = { -1f, -0.5f, 0f, 0.5f, 1f };
        readonly float[] weights = new float[5];
        readonly bool[] valid = new bool[5];
        readonly float[] xStops = new float[5];

        public TrackGenerator(TrackTuning t, DifficultyCurve diff)
        {
            this.t = t; this.diff = diff;
            tanG = Mathf.Tan(t.groundSlopeDeg * Mathf.Deg2Rad);
        }

        public int NextChunkIndex => nextChunk;
        public int ChunkLength => t.chunkLength;
        /// <summary>Lateral position of the next chunk start in unshifted space.</summary>
        public float UnshiftedX => x + xOffset;
        public float Heading => psi;
        public float XOffset => xOffset;
        /// <summary>World z converted to the unshifted run frame.</summary>
        public float UnshiftZ(float worldZ) => worldZ - groundOriginZ;

        public void Reset(int seed)
        {
            rng = new System.Random(seed);
            x = z = psi = kPrev = 0f;
            xOffset = 0f;
            groundOriginY = 0f; groundOriginZ = 0f;
            phaseA = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            phaseB = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            nextChunk = 0;
            ClampEvents = 0; FallbackEvents = 0;
        }

        /// <summary>Test hook: start from an arbitrary unshifted lateral position and heading.</summary>
        public void SetStateForTest(float unshiftedX, float headingDeg)
        {
            x = unshiftedX - xOffset; psi = headingDeg;
        }

        public float GroundY(float worldZ) => groundOriginY - tanG * (worldZ - groundOriginZ);

        public float Bump(float s)
        {
            float baseH = t.bumpAmp1 + t.bumpAmp2;
            return baseH + t.bumpAmp1 * Mathf.Sin(2f * Mathf.PI * s / t.bumpLen1 + phaseA)
                         + t.bumpAmp2 * Mathf.Sin(2f * Mathf.PI * s / t.bumpLen2 + phaseB);
        }

        static float Smooth10(int o)
        {
            float u = Mathf.Clamp01(o / 10f);
            return u * u * (3f - 2f * u);
        }

        float StepK(int o, float kFrom, float kTo, float heading, ref bool clamped)
        {
            float k = Mathf.Lerp(kFrom, kTo, Smooth10(o));
            if (Mathf.Abs(heading + k) > t.hardMaxHeading) { k = 0f; clamped = true; }
            return k;
        }

        void Simulate(float sx, float sp, float kFrom, float kTo, out float xe, out float pe)
        {
            bool dummy = false;
            for (int o = 0; o < t.chunkLength; o++)
            {
                float k = StepK(o, kFrom, kTo, sp, ref dummy);
                sp += k;
                sx += Mathf.Sin(sp * Mathf.Deg2Rad);
            }
            xe = sx; pe = sp;
        }

        float ChooseYawRate(int chunkIndex, float dist)
        {
            if (chunkIndex < t.straightStartChunks) return 0f;
            float kMax = Mathf.Max(0.01f, diff.MaxYawRate(dist));
            float curveChance = Mathf.Clamp01(diff.CurveChance(dist));
            float r = 57.2958f / kMax;
            float xu = x + xOffset;
            float total = 0f;
            int best = 2; float bestStop = float.MaxValue;
            for (int c = 0; c < 5; c++)
            {
                float k = CandFactor[c] * kMax;
                Simulate(xu, psi, kPrev, k, out float xe, out float pe);
                float peRes = pe + k * 5f;
                float xStop = xe + Mathf.Sign(peRes) * r * (1f - Mathf.Cos(peRes * Mathf.Deg2Rad));
                xStops[c] = xStop;
                valid[c] = Mathf.Abs(pe) <= t.maxHeading && Mathf.Abs(xe) <= t.corridorX && Mathf.Abs(xStop) <= t.corridorStopX;
                weights[c] = valid[c] ? (c == 2 ? 1f - curveChance : curveChance * 0.25f) : 0f;
                total += weights[c];
                if (Mathf.Abs(xStop) < bestStop) { bestStop = Mathf.Abs(xStop); best = c; }
            }
            double roll = rng.NextDouble();
            if (total <= 0f)
            {
                FallbackEvents++;
                return CandFactor[best] * kMax;
            }
            float pick = (float)roll * total;
            for (int c = 0; c < 5; c++)
            {
                if (weights[c] <= 0f) continue;
                if (pick < weights[c]) return CandFactor[c] * kMax;
                pick -= weights[c];
            }
            for (int c = 4; c >= 0; c--) if (weights[c] > 0f) return CandFactor[c] * kMax;
            return 0f;
        }

        /// <summary>Generates the next chunk into the path. dist = chunkStart − runStartS (for difficulty).</summary>
        public int GenerateChunk(TrackPath path, float dist)
        {
            int k = nextChunk;
            int L = t.chunkLength;
            int cs = k * L;
            float kCand = ChooseYawRate(k, dist);

            float sx = x, sz = z, sp = psi;
            float saveX = 0f, saveZ = 0f, saveP = 0f;
            for (int o = 0; o <= L + 1; o++)
            {
                int idx = cs + o;
                var sample = new TrackSample();
                float gap = t.clearance + Bump(idx);
                sample.pos = new Vector3(sx, GroundY(sz) + gap, sz);
                sample.groundGap = gap;
                if (o == L) { saveX = sx; saveZ = sz; saveP = sp; }
                if (o <= L)
                {
                    bool clamped = false;
                    float kk = StepK(o, kPrev, kCand, sp, ref clamped);
                    if (clamped && o < L) ClampEvents++;
                    sample.yawRate = kk;
                    sp += kk;
                    sx += Mathf.Sin(sp * Mathf.Deg2Rad);
                    sz += Mathf.Cos(sp * Mathf.Deg2Rad);
                }
                else
                {
                    sample.yawRate = kCand;
                }
                path.Write(idx, sample);
            }

            // Frames for cs..cs+L use the true forward difference; the lookahead reuses the previous frame.
            for (int i = cs; i <= cs + L; i++)
            {
                ref TrackSample a = ref path.RefAt(i);
                Vector3 next = path.PositionAt(i + 1);
                Vector3 fwd = (next - a.pos).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                a.fwd = fwd; a.right = right; a.up = Vector3.Cross(fwd, right);
            }
            {
                ref TrackSample last = ref path.RefAt(cs + L);
                ref TrackSample look = ref path.RefAt(cs + L + 1);
                look.fwd = last.fwd; look.right = last.right; look.up = last.up;
            }

            x = saveX; z = saveZ; psi = saveP; kPrev = kCand;
            nextChunk = k + 1;
            if (path.IsEmpty) path.SetMinIndex(cs);
            path.SetMaxIndex(cs + L);
            return k;
        }

        public void Shift(Vector3 delta)
        {
            x += delta.x; z += delta.z;
            xOffset -= delta.x;
            groundOriginY += delta.y; groundOriginZ += delta.z;
        }
    }
}
