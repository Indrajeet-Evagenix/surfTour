using SurfTour.Core;
using UnityEngine;

namespace SurfTour.Track
{
    /// <summary>Ring buffer of 1 m samples indexed by absolute sample index (design 4.5).</summary>
    public sealed class TrackPath
    {
        public const int Capacity = 1024;
        readonly TrackSample[] ring = new TrackSample[Capacity];

        /// <summary>Lowest valid index (inclusive).</summary>
        public int MinIndex { get; private set; }
        /// <summary>Highest index with a valid frame (inclusive). -1 when empty.</summary>
        public int MaxIndex { get; private set; } = -1;
        public bool IsEmpty => MaxIndex < MinIndex;

        public void Clear() { MinIndex = 0; MaxIndex = -1; }

        static int Slot(int index) { int m = index % Capacity; return m < 0 ? m + Capacity : m; }

        /// <summary>Writes a raw sample. The writer guarantees indices are contiguous.</summary>
        public void Write(int index, in TrackSample s)
        {
            ring[Slot(index)] = s;
        }

        public ref TrackSample RefAt(int index) => ref ring[Slot(index)];

        /// <summary>Marks [.., maxIndex] valid. Drops the oldest samples if the buffer would overflow.</summary>
        public void SetMaxIndex(int maxIndex)
        {
            MaxIndex = maxIndex;
            // keep two spare slots for the lookahead sample
            if (MaxIndex - MinIndex + 3 > Capacity) MinIndex = MaxIndex - Capacity + 3;
        }

        public void SetMinIndex(int minIndex) { MinIndex = minIndex; }

        public void ReleaseBefore(int index)
        {
            if (index > MinIndex) MinIndex = Mathf.Min(index, MaxIndex);
        }

        public Vector3 PositionAt(int index) => ring[Slot(index)].pos;
        public float YawRateAt(int index) => ring[Slot(index)].yawRate;
        public float GroundGapAt(int index) => ring[Slot(index)].groundGap;

        public bool Contains(float s) => !IsEmpty && s >= MinIndex && s <= MaxIndex;

        /// <summary>Interpolated frame at s. Out-of-window queries clamp and warn once per run.</summary>
        public void GetFrame(float s, out TrackFrame f)
        {
            if (IsEmpty) { f = default; f.fwd = Vector3.forward; f.right = Vector3.right; f.up = Vector3.up; return; }
            if (float.IsNaN(s)) s = MinIndex;
            if (s < MinIndex) { GameLog.TrackRangeOnce(); s = MinIndex; }
            if (s > MaxIndex) { GameLog.TrackRangeOnce(); s = MaxIndex; }
            int i = Mathf.FloorToInt(s);
            if (i >= MaxIndex) i = MaxIndex - 1;
            if (i < MinIndex) i = MinIndex;
            float t = s - i;
            if (MaxIndex == MinIndex) { i = MinIndex; t = 0f; }
            ref TrackSample a = ref ring[Slot(i)];
            ref TrackSample b = ref ring[Slot(MaxIndex == MinIndex ? i : i + 1)];
            f.pos = Vector3.LerpUnclamped(a.pos, b.pos, t);
            f.fwd = Vector3.LerpUnclamped(a.fwd, b.fwd, t).normalized;
            Vector3 up = Vector3.LerpUnclamped(a.up, b.up, t);
            f.right = Vector3.Cross(up, f.fwd).normalized;
            f.up = Vector3.Cross(f.fwd, f.right);
            f.yawRate = Mathf.LerpUnclamped(a.yawRate, b.yawRate, t);
            f.groundGap = Mathf.LerpUnclamped(a.groundGap, b.groundGap, t);
        }

        /// <summary>Floating-origin shift: adds delta to every live sample (plus the lookahead).</summary>
        public void Shift(Vector3 delta)
        {
            if (IsEmpty) return;
            for (int i = MinIndex; i <= MaxIndex + 1; i++) ring[Slot(i)].pos += delta;
        }
    }
}
