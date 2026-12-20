using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>Sets Text at most every 0.1 s and only when the value changes (design 15.2, NFR-1).</summary>
    public sealed class ThrottledIntText
    {
        readonly Text text;
        readonly string suffix;
        int lastValue = int.MinValue;
        float sinceUpdate = 1f;

        public ThrottledIntText(Text text, string suffix = "") { this.text = text; this.suffix = suffix; }

        public void Set(int value, float udt, bool force = false)
        {
            sinceUpdate += udt;
            if (value == lastValue) return;
            if (!force && sinceUpdate < 0.1f) return;
            sinceUpdate = 0f;
            lastValue = value;
            text.text = suffix.Length == 0 ? value.ToString() : value.ToString() + suffix;
        }

        public void Invalidate() { lastValue = int.MinValue; sinceUpdate = 1f; }
    }
}
