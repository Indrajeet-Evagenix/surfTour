using UnityEngine;

namespace SurfTour.Core
{
    /// <summary>Prewarmed stack pool of GameObjects cloned from a template. Grows with one Warning if exhausted.</summary>
    public sealed class ComponentPool
    {
        readonly GameObject template;
        readonly Transform parent;
        readonly string name;
        GameObject[] stack;
        int count;
        int total;
        bool warned;

        public int Total => total;
        public int Available => count;
        public int InUse => total - count;
        public int PeakInUse { get; private set; }

        public ComponentPool(string name, GameObject template, Transform parent, int prewarm)
        {
            this.name = name; this.template = template; this.parent = parent;
            stack = new GameObject[Mathf.Max(4, prewarm)];
            for (int i = 0; i < prewarm; i++) Push(Create());
        }

        GameObject Create()
        {
            var go = Object.Instantiate(template, parent, false);
            go.name = name;
            go.SetActive(false);
            total++;
            return go;
        }

        void Push(GameObject go)
        {
            if (count == stack.Length)
            {
                var bigger = new GameObject[stack.Length * 2];
                System.Array.Copy(stack, bigger, count);
                stack = bigger;
            }
            stack[count++] = go;
        }

        public GameObject Get()
        {
            GameObject go;
            if (count > 0) go = stack[--count];
            else
            {
                if (!warned) { warned = true; GameLog.Warn("Pool exhausted: " + name); }
                go = Create();
            }
            go.SetActive(true);
            if (InUse > PeakInUse) PeakInUse = InUse;
            return go;
        }

        public void Release(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            Push(go);
        }
    }
}
