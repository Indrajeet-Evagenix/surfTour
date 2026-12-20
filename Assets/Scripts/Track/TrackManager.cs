using System;
using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Gameplay;
using UnityEngine;

namespace SurfTour.Track
{
    /// <summary>Streams chunks ahead of the rider and recycles them behind (design 4.5). Ticked by GameController.</summary>
    public sealed class TrackManager : MonoBehaviour, IWorldShiftListener
    {
        public TrackPath Path { get; private set; }
        public TrackGenerator Generator { get; private set; }

        /// <summary>Raised after a chunk's samples and mesh exist: (chunkIndex).</summary>
        public event Action<int> ChunkGenerated;

        TrackTuning t;
        TrackMeshBuilder builder;
        TrackChunkView[] pool;
        TrackChunkView[] active;   // ordered oldest → newest
        int activeCount;
        float runStartS;

        public void Init(GameTuning tuning, DifficultyCurve diff, Material mat)
        {
            t = tuning.track;
            Path = new TrackPath();
            Generator = new TrackGenerator(t, diff);
            builder = new TrackMeshBuilder(t);
            pool = new TrackChunkView[PoolSizes.TrackChunks];
            active = new TrackChunkView[PoolSizes.TrackChunks];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("Chunk");
                go.transform.SetParent(transform, false);
                var v = go.AddComponent<TrackChunkView>();
                v.Init(mat, builder.VertexCount);
                go.SetActive(false);
                pool[i] = v;
            }
        }

        public float RunStartS => runStartS;
        public float ChunkLength => t.chunkLength;

        public void ResetForRun(int seed, float runStart)
        {
            runStartS = runStart;
            for (int i = 0; i < activeCount; i++) { active[i].Clear(); active[i].gameObject.SetActive(false); }
            activeCount = 0;
            Path.Clear();
            Generator.Reset(seed);
            GameLog.ResetTrackRangeWarning();
            while (Path.MaxIndex < runStart + t.viewAhead && activeCount < pool.Length) GenerateOne();
        }

        TrackChunkView TakeView()
        {
            for (int i = 0; i < pool.Length; i++)
                if (pool[i].ChunkIndex < 0) return pool[i];
            // all in use: recycle the oldest
            var oldest = active[0];
            RemoveOldest();
            return oldest;
        }

        void RemoveOldest()
        {
            if (activeCount == 0) return;
            active[0].Clear();
            active[0].gameObject.SetActive(false);
            for (int i = 1; i < activeCount; i++) active[i - 1] = active[i];
            activeCount--;
            active[activeCount] = null;
        }

        void GenerateOne()
        {
            int k = Generator.NextChunkIndex;
            float dist = k * t.chunkLength - runStartS;
            Generator.GenerateChunk(Path, dist);
            var view = TakeView();
            view.gameObject.SetActive(true);
            view.Build(builder, Path, k, t.chunkLength);
            active[activeCount++] = view;
            ChunkGenerated?.Invoke(k);
        }

        /// <summary>Generates at most one chunk and recycles chunks behind the rider.</summary>
        public void Tick(float riderS)
        {
            while (activeCount > 0 && active[0].EndIndex < riderS - t.keepBehind) RemoveOldest();
            Path.ReleaseBefore(Mathf.FloorToInt(riderS - 120f));
            if (Path.MaxIndex < riderS + t.viewAhead) GenerateOne();
        }

        public void OnWorldShift(Vector3 delta)
        {
            Path.Shift(delta);
            Generator.Shift(delta);
            for (int i = 0; i < activeCount; i++) active[i].transform.position += delta;
        }
    }
}
