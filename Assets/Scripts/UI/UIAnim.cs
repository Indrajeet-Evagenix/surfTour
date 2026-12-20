using UnityEngine;

namespace SurfTour.UI
{
    /// <summary>Tiny tween runner with 32 reusable slots, ticked by UIRoot on unscaled time (design 15.2).</summary>
    public sealed class UIAnim
    {
        enum Kind { None, Alpha, Scale }

        struct Slot
        {
            public Kind kind;
            public CanvasGroup group;
            public Transform target;
            public float from, to, time, duration;
        }

        readonly Slot[] slots = new Slot[32];

        int Find(Object target, Kind kind)
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].kind == kind && (kind == Kind.Alpha ? (Object)slots[i].group : slots[i].target) == target) return i;
            for (int i = 0; i < slots.Length; i++) if (slots[i].kind == Kind.None) return i;
            return -1;
        }

        public void Fade(CanvasGroup g, float from, float to, float duration)
        {
            int i = Find(g, Kind.Alpha);
            if (i < 0) { g.alpha = to; return; }
            slots[i] = new Slot { kind = Kind.Alpha, group = g, from = from, to = to, duration = Mathf.Max(0.001f, duration) };
            g.alpha = from;
        }

        public void Scale(Transform t, float from, float to, float duration)
        {
            int i = Find(t, Kind.Scale);
            if (i < 0) { t.localScale = new Vector3(to, to, 1f); return; }
            slots[i] = new Slot { kind = Kind.Scale, target = t, from = from, to = to, duration = Mathf.Max(0.001f, duration) };
            t.localScale = new Vector3(from, from, 1f);
        }

        public void Tick(float udt)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                ref Slot s = ref slots[i];
                if (s.kind == Kind.None) continue;
                s.time += udt;
                float p = Mathf.Clamp01(s.time / s.duration);
                float v = Mathf.Lerp(s.from, s.to, p);
                if (s.kind == Kind.Alpha) { if (s.group != null) s.group.alpha = v; else s.kind = Kind.None; }
                else { if (s.target != null) s.target.localScale = new Vector3(v, v, 1f); else s.kind = Kind.None; }
                if (p >= 1f) { s.kind = Kind.None; s.group = null; s.target = null; }
            }
        }
    }
}
