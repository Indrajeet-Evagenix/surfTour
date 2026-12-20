using System;
using System.Text;
using SurfTour.Core;
using UnityEngine;

namespace SurfTour.Config
{
    [Serializable] public class TrackTuning
    {
        public int chunkLength = 40;
        public float viewAhead = 320f;
        public float keepBehind = 60f;
        public float rowStep = 2f;
        public float pipeRadius = 7f;
        public float rimAngle = 75f;
        public float riderMaxAngle = 68f;
        public float lipWidth = 1.2f;
        public float skirtLateral = 14f;
        public float clearance = 1.0f;
        public float groundSlopeDeg = 9f;
        public float bumpAmp1 = 0.9f;
        public float bumpLen1 = 180f;
        public float bumpAmp2 = 0.6f;
        public float bumpLen2 = 73f;
        public float corridorX = 45f;
        public float corridorStopX = 60f;
        public float maxHeading = 40f;
        public float hardMaxHeading = 45f;
        public int straightStartChunks = 2;
        public float shiftThreshold = 1500f;
    }

    [Serializable] public class RiderTuning
    {
        public float steerDegPerScreen = 150f;
        public float steerSmooth = 0.06f;
        public float maxLateralRate = 200f;
        public float airLateralRate = 100f;
        public float airSteerFactor = 0.5f;
        public float wallHoldAngle = 20f;
        public float wallSlideBack = 45f;
        public float curveDrift = 0.8f;
        public float jumpVel = 8.5f;
        public float rampVelSmall = 11.5f;
        public float rampVelBig = 15f;
        public float gravity = 28f;
        public float flipRate = 600f;
        public float flipAssistDeg = 100f;
        public float perfectTol = 15f;
        public float okTol = 45f;
        public float boostPerFlip = 3f;
        public float boostPerfect = 2f;
        public float boostMax = 10f;
        public float boostDecay = 2f;
        public float speedAccel = 12f;
        public float halfLength = 0.5f;
        public float halfWidth = 0.45f;
    }

    [Serializable] public class DifficultyTuning
    {
        public float rampDistance = 3000f;
        public float speedStart = 18f;
        public float speedRamp = 14f;
        public float speedLatePerM = 0.0005f;
        public float speedCap = 36f;
        public float rowGapStart = 40f;
        public float rowGapEnd = 18f;
        public float oneObstacleUntil = 400f;
        public float twoObstaclesUntil = 1500f;
        public float pillarsFrom = 800f;
        public float rampGapStart = 140f;
        public float rampGapEnd = 110f;
        public float bigRampStart = 0.10f;
        public float bigRampEnd = 0.40f;
        public float yawRateStart = 0.5f;
        public float yawRateEnd = 1.3f;
        public float curveChanceStart = 0.5f;
        public float curveChanceEnd = 0.8f;
        public float safeStart = 80f;
        public float rampsFrom = 120f;
    }

    [Serializable] public class SpawnTuning
    {
        public float[] laneAngles = { -50f, -25f, 0f, 25f, 50f };
        public float stoneBlockChance = 0.30f;
        public float pillarChance = 0.25f;
        public float coinLineChance = 0.55f;
        public int coinLineMin = 6;
        public int coinLineMax = 10;
        public float coinSpacing = 2.5f;
        public float coinHeight = 0.6f;
        public int coinArcCount = 8;
        public float rampApproachClear = 15f;
        public float rampLandingMargin = 6f;
        public float rampHalfLength = 3f;
        public float coinPickupVertical = 1.3f;
    }

    [Serializable] public class ScoreTuning
    {
        public int pointsPerMeter = 1;
        public int pointsPerCoin = 10;
        public int pointsPerFlip = 150;
        public int perfectBonus = 100;
        public float comboWindow = 5f;
        public int comboMaxMult = 5;
    }

    [Serializable] public class ReviveTuning
    {
        public float rewindMeters = 10f;
        public float clearAhead = 50f;
        public float invulnSeconds = 2.5f;
        public float offerSeconds = 5f;
        public int coinBaseCost = 100;
        public int maxCoinRevives = 2;
        public float restartSpeedFactor = 0.6f;
    }

    [Serializable] public class AdTuning
    {
        public bool forceMock = false;
        public int interstitialMinLifetimeRuns = 3;
        public int interstitialEveryNRuns = 3;
        public float mockRewardedSeconds = 3f;
        public float mockInterstitialSeconds = 2f;
        public float mockNotReadyChance = 0f;
    }

    [Serializable] public class CameraTuning
    {
        public float back = 9f;
        public float up = 4.2f;
        public float lookAhead = 8f;
        public float lateralFollow = 0.55f;
        public float posSmooth = 0.10f;
        public float rotSharpness = 10f;
        public float fov = 60f;
        public float boostFov = 4f;
        public float landKickFov = 6f;
        public float shakeAmp = 0.25f;
        public float shakeTime = 0.3f;
    }

    [Serializable] public class InputTuning
    {
        public float swipeMinDist = 0.05f;
        public float swipeMaxTime = 0.30f;
        public float swipeVerticalRatio = 1.2f;
        public float holdMinTime = 0.12f;
        public float wallHoldDragEps = 0.002f;
    }

    /// <summary>All gameplay numbers (design 18). Runtime always works on an Instantiate'd copy.</summary>
    [CreateAssetMenu(menuName = "Surf Tour/Game Tuning", fileName = "GameTuning")]
    public sealed class GameTuning : ScriptableObject
    {
        public TrackTuning track = new TrackTuning();
        public RiderTuning rider = new RiderTuning();
        public DifficultyTuning difficulty = new DifficultyTuning();
        public SpawnTuning spawn = new SpawnTuning();
        public ScoreTuning score = new ScoreTuning();
        public ReviveTuning revive = new ReviveTuning();
        public AdTuning ads = new AdTuning();
        public CameraTuning cam = new CameraTuning();
        public InputTuning input = new InputTuning();

        public static GameTuning CreateDefault() => CreateInstance<GameTuning>();

#if UNITY_EDITOR
        void OnValidate() { Sanitize(false); }
#endif

        /// <summary>Clamps every field to its valid range. Returns the number of clamped fields.</summary>
        public int Sanitize(bool log = true)
        {
            if (track == null) track = new TrackTuning();
            if (rider == null) rider = new RiderTuning();
            if (difficulty == null) difficulty = new DifficultyTuning();
            if (spawn == null) spawn = new SpawnTuning();
            if (score == null) score = new ScoreTuning();
            if (revive == null) revive = new ReviveTuning();
            if (ads == null) ads = new AdTuning();
            if (cam == null) cam = new CameraTuning();
            if (input == null) input = new InputTuning();

            var sb = new StringBuilder();
            track.chunkLength = ClampI(track.chunkLength, 20, 80, "track.chunkLength", sb);
            track.viewAhead = Clamp(track.viewAhead, 160f, 600f, "track.viewAhead", sb);
            track.keepBehind = Clamp(track.keepBehind, 20f, 120f, "track.keepBehind", sb);
            track.rowStep = Clamp(track.rowStep, 1f, 4f, "track.rowStep", sb);
            track.pipeRadius = Clamp(track.pipeRadius, 4f, 12f, "track.pipeRadius", sb);
            track.rimAngle = Clamp(track.rimAngle, 50f, 85f, "track.rimAngle", sb);
            track.riderMaxAngle = Clamp(track.riderMaxAngle, 30f, track.rimAngle - 3f, "track.riderMaxAngle", sb);
            track.clearance = Clamp(track.clearance, 0.5f, 3f, "track.clearance", sb);
            track.groundSlopeDeg = Clamp(track.groundSlopeDeg, 3f, 15f, "track.groundSlopeDeg", sb);
            track.bumpLen1 = Clamp(track.bumpLen1, 10f, 1000f, "track.bumpLen1", sb);
            track.bumpLen2 = Clamp(track.bumpLen2, 10f, 1000f, "track.bumpLen2", sb);
            track.shiftThreshold = Clamp(track.shiftThreshold, 200f, 5000f, "track.shiftThreshold", sb);

            rider.steerDegPerScreen = Clamp(rider.steerDegPerScreen, 60f, 400f, "rider.steerDegPerScreen", sb);
            rider.steerSmooth = Clamp(rider.steerSmooth, 0.01f, 0.3f, "rider.steerSmooth", sb);
            rider.wallSlideBack = Clamp(rider.wallSlideBack, 10f, 120f, "rider.wallSlideBack", sb);
            rider.curveDrift = Clamp(rider.curveDrift, 0f, 2f, "rider.curveDrift", sb);
            rider.gravity = Clamp(rider.gravity, 10f, 60f, "rider.gravity", sb);
            rider.flipRate = Clamp(rider.flipRate, 300f, 1200f, "rider.flipRate", sb);
            rider.flipAssistDeg = Clamp(rider.flipAssistDeg, 0f, 180f, "rider.flipAssistDeg", sb);
            rider.perfectTol = Clamp(rider.perfectTol, 1f, 45f, "rider.perfectTol", sb);
            rider.okTol = Clamp(rider.okTol, rider.perfectTol, 90f, "rider.okTol", sb);
            rider.jumpVel = Clamp(rider.jumpVel, 1f, 30f, "rider.jumpVel", sb);
            rider.boostMax = Clamp(rider.boostMax, 0f, 30f, "rider.boostMax", sb);

            difficulty.rampDistance = Clamp(difficulty.rampDistance, 100f, 100000f, "difficulty.rampDistance", sb);
            difficulty.speedCap = Clamp(difficulty.speedCap, 5f, 80f, "difficulty.speedCap", sb);
            difficulty.rowGapEnd = Clamp(difficulty.rowGapEnd, 8f, 200f, "difficulty.rowGapEnd", sb);
            difficulty.rowGapStart = Clamp(difficulty.rowGapStart, 8f, 200f, "difficulty.rowGapStart", sb);
            difficulty.rampGapEnd = Clamp(difficulty.rampGapEnd, 40f, 1000f, "difficulty.rampGapEnd", sb);
            difficulty.rampGapStart = Clamp(difficulty.rampGapStart, 40f, 1000f, "difficulty.rampGapStart", sb);

            if (spawn.laneAngles == null || spawn.laneAngles.Length != 5)
            {
                spawn.laneAngles = new[] { -50f, -25f, 0f, 25f, 50f };
                sb.Append("spawn.laneAngles ");
            }
            spawn.coinSpacing = Clamp(spawn.coinSpacing, 0.5f, 10f, "spawn.coinSpacing", sb);
            spawn.coinLineMin = ClampI(spawn.coinLineMin, 1, 20, "spawn.coinLineMin", sb);
            spawn.coinLineMax = ClampI(spawn.coinLineMax, spawn.coinLineMin, 20, "spawn.coinLineMax", sb);
            spawn.coinArcCount = ClampI(spawn.coinArcCount, 0, 12, "spawn.coinArcCount", sb);

            score.comboMaxMult = ClampI(score.comboMaxMult, 1, 20, "score.comboMaxMult", sb);
            revive.maxCoinRevives = ClampI(revive.maxCoinRevives, 0, 5, "revive.maxCoinRevives", sb);
            revive.coinBaseCost = ClampI(revive.coinBaseCost, 0, 100000, "revive.coinBaseCost", sb);
            revive.offerSeconds = Clamp(revive.offerSeconds, 1f, 30f, "revive.offerSeconds", sb);
            ads.mockNotReadyChance = Clamp(ads.mockNotReadyChance, 0f, 1f, "ads.mockNotReadyChance", sb);
            input.wallHoldDragEps = Clamp(input.wallHoldDragEps, 0f, 0.05f, "input.wallHoldDragEps", sb);

            int clamped = 0;
            if (sb.Length > 0)
            {
                for (int i = 0; i < sb.Length; i++) if (sb[i] == ' ') clamped++;
                if (log) GameLog.Warn("Tuning values clamped: " + sb.ToString().Trim());
            }
            if (log && rider.wallSlideBack <= rider.curveDrift * difficulty.yawRateEnd * difficulty.speedCap)
                GameLog.Warn("Tuning: wallSlideBack does not exceed the maximum curve drift; a curve could pin an idle rider to the wall");
            return clamped;
        }

        static float Clamp(float v, float lo, float hi, string name, StringBuilder sb)
        {
            if (float.IsNaN(v)) { sb.Append(name).Append(' '); return lo; }
            if (v < lo) { sb.Append(name).Append(' '); return lo; }
            if (v > hi) { sb.Append(name).Append(' '); return hi; }
            return v;
        }

        static int ClampI(int v, int lo, int hi, string name, StringBuilder sb)
        {
            if (v < lo) { sb.Append(name).Append(' '); return lo; }
            if (v > hi) { sb.Append(name).Append(' '); return hi; }
            return v;
        }
    }
}
