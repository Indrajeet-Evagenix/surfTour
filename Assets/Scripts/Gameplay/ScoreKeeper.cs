using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>Distance, flip and coin points with combo chain (design 9).</summary>
    public sealed class ScoreKeeper
    {
        static readonly string[] FlipText =
        {
            "", "FLIP!", "FLIP x2!", "FLIP x3!", "FLIP x4!", "FLIP x5!", "FLIP x6!", "FLIP x7!", "FLIP x8!", "FLIP x9!"
        };
        const string FlipTextMax = "FLIP x9+!";
        public const string PerfectText = "PERFECT LANDING";
        static readonly string[] ComboText = { "", "", "COMBO x2", "COMBO x3", "COMBO x4", "COMBO x5" };

        readonly ScoreTuning t;
        long flipPoints, coinPoints;
        float maxDist;
        float lastFlipLandingTime = -1000f;

        public int Chain { get; private set; }
        public int Multiplier { get; private set; } = 1;

        public ScoreKeeper(ScoreTuning t) { this.t = t; }

        public void Reset()
        {
            flipPoints = coinPoints = 0; maxDist = 0f; Chain = 0; Multiplier = 1; lastFlipLandingTime = -1000f;
        }

        public void SetMaxDistance(float d) { if (d > maxDist) maxDist = d; }
        public float MaxDistance => maxDist;
        public long DistancePoints => (long)Mathf.Floor(maxDist) * t.pointsPerMeter;
        public long FlipPoints => flipPoints;
        public long CoinPoints => coinPoints;

        public void OnCoin() { coinPoints += t.pointsPerCoin; }

        public void OnFlipLanding(int flips, bool perfect, float time)
        {
            if (time - lastFlipLandingTime <= t.comboWindow) Chain++;
            else Chain = 1;
            Multiplier = Mathf.Min(Chain, t.comboMaxMult);
            flipPoints += (long)flips * t.pointsPerFlip * Multiplier + (perfect ? t.perfectBonus : 0);
            lastFlipLandingTime = time;
        }

        public void ResetCombo() { Chain = 0; Multiplier = 1; lastFlipLandingTime = -1000f; }

        public long TotalLong => DistancePoints + flipPoints + coinPoints;
        public int Total => (int)System.Math.Min(TotalLong, int.MaxValue);

        public static string FlipLabel(int flips)
        {
            if (flips <= 0) return "";
            return flips < FlipText.Length ? FlipText[flips] : FlipTextMax;
        }

        public static string ComboLabel(int chain)
        {
            if (chain < 2) return "";
            return ComboText[Mathf.Min(chain, ComboText.Length - 1)];
        }
    }
}
