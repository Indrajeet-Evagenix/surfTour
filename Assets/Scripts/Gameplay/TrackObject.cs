using UnityEngine;

namespace SurfTour.Gameplay
{
    public enum ObjKind : byte { Cactus, StoneBlock, Pillar, Ramp, Coin }

    /// <summary>A planned or live track object (design 6.1).</summary>
    public struct TrackObject
    {
        public ObjKind kind;
        public int variant;          // ramp: 0 small, 1 big
        public int lane;
        public float s, theta, h;
        public float halfLength, halfWidth, height;
        public bool active;
        public bool lineCoin;        // coin belongs to a coin line (not an arc)
        public Transform view;       // pooled view (null in tests)

        public bool IsObstacle => kind == ObjKind.Cactus || kind == ObjKind.StoneBlock || kind == ObjKind.Pillar;

        public static TrackObject Make(ObjKind kind, int variant, int lane, float s, float theta, float h)
        {
            var o = new TrackObject { kind = kind, variant = variant, lane = lane, s = s, theta = theta, h = h, active = true };
            switch (kind)
            {
                case ObjKind.Cactus: o.halfLength = 0.4f; o.halfWidth = 0.6f; o.height = 2.2f; break;
                case ObjKind.StoneBlock: o.halfLength = 0.8f; o.halfWidth = 1.1f; o.height = 1.0f; break;
                case ObjKind.Pillar: o.halfLength = 0.7f; o.halfWidth = 0.8f; o.height = 3.2f; break;
                case ObjKind.Ramp: o.halfLength = 3.0f; o.halfWidth = 1.8f; o.height = 1.2f; break;
                case ObjKind.Coin: o.halfLength = 0.5f; o.halfWidth = 0.6f; o.height = 0f; break;
            }
            return o;
        }
    }

    /// <summary>s-sorted ring list of TrackObjects with a collision head (design 6.4).</summary>
    public sealed class TrackObjectRing
    {
        readonly TrackObject[] buf;
        int first;
        public int Count { get; private set; }
        /// <summary>Logical index of the first entry the collision scan may need.</summary>
        public int Head { get; private set; }
        public int Capacity => buf.Length;
        public int PeakCount { get; private set; }

        public TrackObjectRing(int capacity) { buf = new TrackObject[capacity]; }

        public int Slot(int logical) => (first + logical) % buf.Length;
        public ref TrackObject AtLogical(int logical) => ref buf[(first + logical) % buf.Length];
        public ref TrackObject AtSlot(int slot) => ref buf[slot];

        public void Clear() { first = 0; Count = 0; Head = 0; }

        /// <summary>Sorted insertion: walks back from the tail. Returns the logical index, or -1 if full.</summary>
        public int Insert(in TrackObject o)
        {
            if (Count >= buf.Length) return -1;
            int i = Count;
            while (i > 0 && AtLogical(i - 1).s > o.s)
            {
                buf[Slot(i)] = buf[Slot(i - 1)];
                i--;
            }
            buf[Slot(i)] = o;
            Count++;
            if (i < Head) Head++;
            if (Count > PeakCount) PeakCount = Count;
            return i;
        }

        public void PopFront()
        {
            if (Count == 0) return;
            buf[first] = default;
            first = (first + 1) % buf.Length;
            Count--;
            if (Head > 0) Head--;
        }

        /// <summary>Moves the head forward past entries that end before sMin.</summary>
        public void AdvanceHead(float sMin)
        {
            while (Head < Count && AtLogical(Head).s < sMin) Head++;
        }

        /// <summary>Moves the head back to the first entry with s ≥ sMin.</summary>
        public void RewindHead(float sMin)
        {
            int i = Head;
            if (i > Count) i = Count;
            while (i > 0 && AtLogical(i - 1).s >= sMin) i--;
            Head = i;
        }

        public bool IsSorted()
        {
            for (int i = 1; i < Count; i++) if (AtLogical(i - 1).s > AtLogical(i).s) return false;
            return true;
        }
    }
}
