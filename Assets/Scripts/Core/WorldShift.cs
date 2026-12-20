using UnityEngine;

namespace SurfTour.Core
{
    public interface IWorldShiftListener
    {
        void OnWorldShift(Vector3 delta);
    }

    /// <summary>Floating-origin rebase (design 4.6). Instance owned by GameController.</summary>
    public sealed class WorldShift
    {
        readonly IWorldShiftListener[] listeners = new IWorldShiftListener[16];
        int count;
        readonly float threshold;
        const float YThreshold = 800f;

        public int ShiftCount { get; private set; }

        public WorldShift(float threshold) { this.threshold = threshold; }

        public void Add(IWorldShiftListener l)
        {
            if (l == null || count >= listeners.Length) return;
            listeners[count++] = l;
        }

        /// <summary>Returns true and notifies listeners when the rider is too far from the origin.</summary>
        public bool Check(Vector3 riderWorldPos)
        {
            if (Mathf.Abs(riderWorldPos.x) <= threshold && Mathf.Abs(riderWorldPos.z) <= threshold && Mathf.Abs(riderWorldPos.y) <= YThreshold)
                return false;
            var delta = new Vector3(-Mathf.Round(riderWorldPos.x), -Mathf.Round(riderWorldPos.y), -Mathf.Round(riderWorldPos.z));
            for (int i = 0; i < count; i++) listeners[i].OnWorldShift(delta);
            ShiftCount++;
            return true;
        }
    }
}
