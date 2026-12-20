using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Gameplay.Visuals;
using SurfTour.Track;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>Pooled near props and far landmarks with track-overlap rejection (design 11.4).</summary>
    public sealed class SceneryManager : MonoBehaviour, IWorldShiftListener
    {
        struct Placed { public GameObject go; public ComponentPool pool; public float key; }

        const int PropCap = 128;
        const int LandmarkCap = 16;

        ComponentPool palm, column, arch, dune;
        ComponentPool pyramid, sphinx, oasis, ruins;
        readonly Placed[] props = new Placed[PropCap];
        int propFirst, propCount;
        readonly Placed[] landmarks = new Placed[LandmarkCap];
        int landmarkCount;

        TrackPath path;
        TrackGenerator gen;
        TrackTuning t;
        System.Random rng = new System.Random(1);
        float nextLandmarkS;

        public void Init(GameTuning tuning, VisualFactory vf, TrackManager tm)
        {
            t = tuning.track;
            path = tm.Path; gen = tm.Generator;
            palm = new ComponentPool(VisualFactory.Palm, vf.CreateTemplate(VisualFactory.Palm), transform, PoolSizes.Palm);
            column = new ComponentPool(VisualFactory.Column, vf.CreateTemplate(VisualFactory.Column), transform, PoolSizes.Column);
            arch = new ComponentPool(VisualFactory.Arch, vf.CreateTemplate(VisualFactory.Arch), transform, PoolSizes.Arch);
            dune = new ComponentPool(VisualFactory.Dune, vf.CreateTemplate(VisualFactory.Dune), transform, PoolSizes.Dune);
            pyramid = new ComponentPool(VisualFactory.Pyramid, vf.CreateTemplate(VisualFactory.Pyramid), transform, PoolSizes.LandmarkPerType);
            sphinx = new ComponentPool(VisualFactory.Sphinx, vf.CreateTemplate(VisualFactory.Sphinx), transform, PoolSizes.LandmarkPerType);
            oasis = new ComponentPool(VisualFactory.Oasis, vf.CreateTemplate(VisualFactory.Oasis), transform, PoolSizes.LandmarkPerType);
            ruins = new ComponentPool(VisualFactory.RuinArches, vf.CreateTemplate(VisualFactory.RuinArches), transform, PoolSizes.LandmarkPerType);
        }

        /// <summary>Call before TrackManager.ResetForRun.</summary>
        public void ResetForRun(int seed, float runStartS)
        {
            for (int i = 0; i < propCount; i++)
            {
                ref Placed p = ref props[(propFirst + i) % PropCap];
                p.pool.Release(p.go); p.go = null;
            }
            propFirst = 0; propCount = 0;
            for (int i = 0; i < landmarkCount; i++) { landmarks[i].pool.Release(landmarks[i].go); landmarks[i].go = null; }
            landmarkCount = 0;
            rng = new System.Random(seed ^ 0x5EED);
            nextLandmarkS = runStartS;
        }

        /// <summary>Near props for chunk k−2 when chunk k exists (80 m look-ahead for the rejection scan).</summary>
        public void OnChunkGenerated(int chunkIndex)
        {
            int k = chunkIndex - 2;
            if (k < 0) return;
            int L = t.chunkLength;
            float cs = k * L;
            for (int side = -1; side <= 1; side += 2)
            {
                int n = rng.Next(0, 3);
                for (int i = 0; i < n; i++)
                {
                    double roll = rng.NextDouble();
                    ComponentPool pool; float radius; float scale = rng.Range(0.8f, 1.3f);
                    if (roll < 0.35) { pool = palm; radius = 3f * scale; }
                    else if (roll < 0.60) { pool = column; radius = 1.5f * scale; }
                    else if (roll < 0.75) { pool = arch; radius = 4f * scale; }
                    else { pool = dune; radius = 10f * scale; }
                    float lat = rng.Range(16f, 35f);
                    float s = cs + rng.Range(0f, L);
                    float yaw = rng.Range(0f, 360f);
                    int si = Mathf.Clamp(Mathf.FloorToInt(s), path.MinIndex, path.MaxIndex);
                    ref TrackSample smp = ref path.RefAt(si);
                    Vector3 p = smp.pos + smp.right * (lat * side);
                    if (Rejected(p, si, radius)) continue;
                    p.y = gen.GroundY(p.z);
                    if (propCount >= PropCap) continue;
                    var go = pool.Get();
                    go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
                    go.transform.localScale = new Vector3(scale, scale, scale);
                    props[(propFirst + propCount) % PropCap] = new Placed { go = go, pool = pool, key = cs + L };
                    propCount++;
                }
            }
        }

        bool Rejected(Vector3 p, int si, float radius)
        {
            int lo = Mathf.Max(path.MinIndex, si - 80), hi = Mathf.Min(path.MaxIndex, si + 80);
            float minD = 16f + radius, minD2 = minD * minD;
            for (int i = lo; i <= hi; i += 4)
            {
                Vector3 q = path.PositionAt(i);
                float dx = q.x - p.x, dz = q.z - p.z;
                if (dx * dx + dz * dz < minD2) return true;
            }
            return false;
        }

        /// <summary>Despawns props behind the rider and places or recycles landmarks.</summary>
        public void Tick(float riderS, Vector3 riderWorldPos)
        {
            while (propCount > 0)
            {
                ref Placed p = ref props[propFirst];
                if (p.key >= riderS - t.keepBehind) break;
                p.pool.Release(p.go); p.go = null;
                propFirst = (propFirst + 1) % PropCap; propCount--;
            }

            for (int i = landmarkCount - 1; i >= 0; i--)
            {
                if (landmarks[i].go.transform.position.z < riderWorldPos.z - 120f)
                {
                    landmarks[i].pool.Release(landmarks[i].go);
                    landmarks[i] = landmarks[landmarkCount - 1];
                    landmarks[landmarkCount - 1].go = null;
                    landmarkCount--;
                }
            }

            if (riderS >= nextLandmarkS && path.Contains(riderS))
            {
                PlaceLandmark(riderS);
                nextLandmarkS = riderS + rng.Range(220f, 350f);
            }
        }

        void PlaceLandmark(float riderS)
        {
            if (landmarkCount >= LandmarkCap) return;
            int type = rng.Next(0, 4);
            ComponentPool pool = type == 0 ? pyramid : type == 1 ? sphinx : type == 2 ? oasis : ruins;
            int si = Mathf.Clamp(Mathf.FloorToInt(riderS), path.MinIndex, path.MaxIndex);
            Vector3 tp = path.PositionAt(si);
            float trackUx = tp.x + gen.XOffset;
            float side = Mathf.Abs(trackUx) < 10f ? (rng.NextDouble() < 0.5 ? -1f : 1f) : -Mathf.Sign(trackUx);
            float ux = side * rng.Range(110f, 180f);
            float wx = ux - gen.XOffset;
            float wz = tp.z + rng.Range(120f, 220f);
            var p = new Vector3(wx, gen.GroundY(wz), wz);
            float yaw = type == 1 ? (side > 0 ? -90f : 90f) : rng.Range(0f, 360f);
            var go = pool.Get();
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
            landmarks[landmarkCount++] = new Placed { go = go, pool = pool, key = 0f };
        }

        public void OnWorldShift(Vector3 delta)
        {
            for (int i = 0; i < propCount; i++) props[(propFirst + i) % PropCap].go.transform.position += delta;
            for (int i = 0; i < landmarkCount; i++) landmarks[i].go.transform.position += delta;
        }
    }
}
