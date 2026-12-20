using System.Collections.Generic;
using SurfTour.Config;
using SurfTour.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SurfTour.Core
{
    /// <summary>Reads legacy Input (first finger only, mouse fallback) and feeds the GestureRecognizer (design 5.1).</summary>
    public sealed class InputRouter
    {
        readonly GestureRecognizer gestures;
        int trackedFinger = -1;
        bool trackedOverUI;
        bool sawTouch;
        bool mouseOverUI;
        PointerEventData ped;
        readonly List<RaycastResult> hits = new List<RaycastResult>(8);

        public InputRouter(InputTuning t) { gestures = new GestureRecognizer(t); }

        bool MouseAllowed
        {
            get
            {
#if UNITY_EDITOR || UNITY_STANDALONE
                const bool platformOk = true;
#else
                bool platformOk = !Input.touchSupported;
#endif
                return platformOk && !sawTouch;
            }
        }

        bool BeganOverUI(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (ped == null) ped = new PointerEventData(es);
            ped.Reset();
            ped.position = screenPos;
            hits.Clear();
            es.RaycastAll(ped, hits);
            return hits.Count > 0;
        }

        public void ResetForPlay()
        {
            trackedFinger = -1;
            trackedOverUI = false;
            bool downNow = Input.touchCount > 0 || (MouseAllowed && Input.mousePresent && Input.GetMouseButton(0));
            gestures.Reset(downNow);
        }

        public RiderInput Poll(bool feed)
        {
            int tc = Input.touchCount;
            if (tc > 0) sawTouch = true;
            if (!feed) return default;

            float w = Screen.width, h = Screen.height, now = Time.unscaledTime;

            if (tc > 0 || trackedFinger >= 0)
            {
                if (trackedFinger < 0)
                {
                    for (int i = 0; i < tc; i++)
                    {
                        var t = Input.GetTouch(i);
                        if (t.phase == TouchPhase.Began)
                        {
                            trackedFinger = t.fingerId;
                            trackedOverUI = BeganOverUI(t.position);
                            return gestures.Feed(true, t.position, trackedOverUI, now, w, h);
                        }
                    }
                    return gestures.Feed(false, Vector2.zero, false, now, w, h);
                }
                for (int i = 0; i < tc; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.fingerId != trackedFinger) continue;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        trackedFinger = -1;
                        return gestures.Feed(false, t.position, false, now, w, h);
                    }
                    return gestures.Feed(true, t.position, trackedOverUI, now, w, h);
                }
                // finger lost (system gesture, app switch)
                trackedFinger = -1;
                return gestures.Feed(false, Vector2.zero, false, now, w, h);
            }

            if (MouseAllowed && Input.mousePresent)
            {
                Vector2 mp = Input.mousePosition;
                if (Input.GetMouseButtonDown(0))
                {
                    mouseOverUI = BeganOverUI(mp);
                    return gestures.Feed(true, mp, mouseOverUI, now, w, h);
                }
                if (Input.GetMouseButton(0)) return gestures.Feed(true, mp, mouseOverUI, now, w, h);
                return gestures.Feed(false, mp, false, now, w, h);
            }
            return gestures.Feed(false, Vector2.zero, false, now, w, h);
        }
    }
}
