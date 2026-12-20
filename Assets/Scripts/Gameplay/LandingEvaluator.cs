using UnityEngine;

namespace SurfTour.Gameplay
{
    public enum LandingKind { Clean, Success, Crash }

    public struct LandingResult
    {
        public LandingKind kind;
        public int flips;
        public float errorDeg;
        public bool perfect;
    }

    /// <summary>Turns accumulated flip angle into a landing result (design 5.3).</summary>
    public static class LandingEvaluator
    {
        public static LandingResult Evaluate(float flipAngle, float perfectTol = 15f, float okTol = 45f)
        {
            var r = new LandingResult();
            r.flips = (int)Mathf.Round(flipAngle / 360f);
            r.errorDeg = Mathf.Abs(flipAngle - 360f * r.flips);
            if (r.errorDeg > okTol) { r.kind = LandingKind.Crash; return r; }
            if (r.flips == 0) { r.kind = LandingKind.Clean; return r; }
            r.kind = LandingKind.Success;
            r.perfect = r.errorDeg <= perfectTol;
            return r;
        }
    }
}
