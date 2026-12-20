using System;
using System.Collections.Generic;

namespace SurfTour.Save
{
    [Serializable] public class SettingsData
    {
        public bool sound = true;
        public bool music = true;
        public bool haptics = true;
    }

    [Serializable] public class AdCounters
    {
        public int lifetimeRuns;
        public int runsSinceInterstitial;
        public int interstitialsShown;
    }

    [Serializable] public class RunStats
    {
        public int totalRuns;
        public int totalFlips;
        public int totalCoinsEarned;
    }

    /// <summary>Save schema v1 (design 13.1). `version` has no initializer so a missing field reads as v0.</summary>
    [Serializable] public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version;
        public int totalCoins = 0;
        public int bestScore = 0;
        public int bestDistance = 0;
        public List<string> ownedRiders = new List<string> { "explorer" };
        public List<string> ownedBoards = new List<string> { "plank" };
        public string equippedRider = "explorer";
        public string equippedBoard = "plank";
        public string lastWorld = "sand";
        public SettingsData settings = new SettingsData();
        public AdCounters ads = new AdCounters();
        public RunStats stats = new RunStats();
        public int firstRunHintsShown = 0;

        public static SaveData CreateDefault()
        {
            var d = new SaveData();
            d.version = CurrentVersion;
            return d;
        }
    }
}
