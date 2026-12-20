using SurfTour.Config;
using SurfTour.Gameplay;
using UnityEngine;

namespace SurfTour.Core
{
    /// <summary>Turns down/position/time samples into drag, swipe and hold signals (design 5.1). Pure.</summary>
    public sealed class GestureRecognizer
    {
        readonly InputTuning t;
        bool wasDown, ignoreTouch, ignoreUntilUp, swipeFired;
        Vector2 startPos, lastPos;
        float startTime, lastTime;

        public GestureRecognizer(InputTuning t) { this.t = t; }

        public void Reset(bool downNow)
        {
            wasDown = false; ignoreTouch = false; swipeFired = false;
            startPos = lastPos = Vector2.zero; startTime = 0f;
            ignoreUntilUp = downNow;
        }

        public RiderInput Feed(bool down, Vector2 pos, bool beganOverUI, float time, float screenW, float screenH)
        {
            var r = new RiderInput();
            if (float.IsNaN(time)) time = lastTime;
            lastTime = time;
            bool validScreen = screenW > 0f && screenH > 0f;
            if (validScreen)
            {
                pos.x = Mathf.Clamp(float.IsNaN(pos.x) ? 0f : pos.x, 0f, screenW);
                pos.y = Mathf.Clamp(float.IsNaN(pos.y) ? 0f : pos.y, 0f, screenH);
            }

            if (ignoreUntilUp)
            {
                if (!down) { ignoreUntilUp = false; wasDown = false; }
                return r;
            }

            if (down && !wasDown)
            {
                wasDown = true;
                ignoreTouch = beganOverUI;
                startPos = lastPos = pos;
                startTime = time;
                swipeFired = false;
                if (ignoreTouch) return r;
                r.touchBegan = true;
                r.touching = true;
                return r;
            }

            if (down)
            {
                if (ignoreTouch) return r;
                r.touching = true;
                if (validScreen) r.dragDeltaX = (pos.x - lastPos.x) / screenW;
                lastPos = pos;
                float dy = pos.y - startPos.y, dx = pos.x - startPos.x;
                float elapsed = time - startTime;
                if (validScreen && !swipeFired && elapsed <= t.swipeMaxTime &&
                    Mathf.Abs(dy) >= t.swipeMinDist * screenH && Mathf.Abs(dy) >= t.swipeVerticalRatio * Mathf.Abs(dx))
                {
                    swipeFired = true;
                    r.swipeVertical = true;
                    r.swipeUp = dy > 0f;
                }
                r.hold = elapsed >= t.holdMinTime;
                return r;
            }

            if (wasDown)
            {
                wasDown = false;
                if (ignoreTouch) { ignoreTouch = false; return r; }
                r.touchEnded = true;
            }
            return r;
        }
    }
}
