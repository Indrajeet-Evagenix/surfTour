using UnityEngine;

namespace SurfTour.UI
{
    /// <summary>Fits its RectTransform to Screen.safeArea. Ticked by UIRoot (no Update).</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect lastSafe;
        int lastW, lastH;
        RectTransform rt;

        public void Tick()
        {
            int w = Screen.width, h = Screen.height;
            if (w <= 0 || h <= 0) return;
            Rect safe = Screen.safeArea;
            if (safe == lastSafe && w == lastW && h == lastH) return;
            lastSafe = safe; lastW = w; lastH = h;
            float xMin = Mathf.Clamp(safe.xMin, 0, w), yMin = Mathf.Clamp(safe.yMin, 0, h);
            float xMax = Mathf.Clamp(safe.xMax, 0, w), yMax = Mathf.Clamp(safe.yMax, 0, h);
            if (rt == null) rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(xMin / w, yMin / h);
            rt.anchorMax = new Vector2(xMax / w, yMax / h);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
