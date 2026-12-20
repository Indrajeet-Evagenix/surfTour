using System;
using System.Collections.Generic;
using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Save
{
    /// <summary>JSON in and out, migration and sanitizing (design 13.2). Pure.</summary>
    public static class SaveSerializer
    {
        public const int MaxListEntries = 64;

        public static string Serialize(SaveData d) => JsonUtility.ToJson(d, false);

        public static SaveData Deserialize(string json, out List<string> issues)
        {
            issues = new List<string>();
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("empty save");
            var d = JsonUtility.FromJson<SaveData>(json);
            if (d == null) throw new FormatException("empty save");

            switch (d.version)
            {
                case 0:
                    MigrateV0ToV1(d);
                    issues.Add("migrated v0 to v1");
                    break;
            }
            if (d.version > SaveData.CurrentVersion) issues.Add("save from newer version");
            Sanitize(d, issues);
            return d;
        }

        static void MigrateV0ToV1(SaveData d)
        {
            if (d.settings == null) d.settings = new SettingsData();
            if (d.ads == null) d.ads = new AdCounters();
            if (d.stats == null) d.stats = new RunStats();
            d.version = 1;
        }

        public static void Sanitize(SaveData d, List<string> issues)
        {
            if (d.settings == null) { d.settings = new SettingsData(); issues.Add("settings reset"); }
            if (d.ads == null) { d.ads = new AdCounters(); issues.Add("ads reset"); }
            if (d.stats == null) { d.stats = new RunStats(); issues.Add("stats reset"); }

            d.totalCoins = NonNeg(d.totalCoins, "totalCoins", issues);
            d.bestScore = NonNeg(d.bestScore, "bestScore", issues);
            d.bestDistance = NonNeg(d.bestDistance, "bestDistance", issues);
            d.firstRunHintsShown = NonNeg(d.firstRunHintsShown, "firstRunHintsShown", issues);
            d.ads.lifetimeRuns = NonNeg(d.ads.lifetimeRuns, "ads.lifetimeRuns", issues);
            d.ads.runsSinceInterstitial = NonNeg(d.ads.runsSinceInterstitial, "ads.runsSinceInterstitial", issues);
            d.ads.interstitialsShown = NonNeg(d.ads.interstitialsShown, "ads.interstitialsShown", issues);
            d.stats.totalRuns = NonNeg(d.stats.totalRuns, "stats.totalRuns", issues);
            d.stats.totalFlips = NonNeg(d.stats.totalFlips, "stats.totalFlips", issues);
            d.stats.totalCoinsEarned = NonNeg(d.stats.totalCoinsEarned, "stats.totalCoinsEarned", issues);

            d.ownedRiders = CleanList(d.ownedRiders, ShopCategory.Rider, "ownedRiders", issues);
            d.ownedBoards = CleanList(d.ownedBoards, ShopCategory.Board, "ownedBoards", issues);

            if (string.IsNullOrEmpty(d.equippedRider) || !d.ownedRiders.Contains(d.equippedRider))
            {
                d.equippedRider = ShopCatalog.DefaultRider; issues.Add("equippedRider reset");
            }
            if (string.IsNullOrEmpty(d.equippedBoard) || !d.ownedBoards.Contains(d.equippedBoard))
            {
                d.equippedBoard = ShopCatalog.DefaultBoard; issues.Add("equippedBoard reset");
            }
            if (!WorldCatalog.CanStart(d.lastWorld))
            {
                d.lastWorld = WorldCatalog.SandId; issues.Add("lastWorld reset");
            }
        }

        static int NonNeg(int v, string name, List<string> issues)
        {
            if (v >= 0) return v;
            issues.Add(name + " clamped");
            return 0;
        }

        static List<string> CleanList(List<string> src, ShopCategory cat, string name, List<string> issues)
        {
            var result = new List<string>(8);
            if (src == null) { issues.Add(name + " reset"); src = new List<string>(); }
            int n = Math.Min(src.Count, MaxListEntries);
            if (src.Count > MaxListEntries) issues.Add(name + " truncated");
            for (int i = 0; i < n; i++)
            {
                string id = src[i];
                if (string.IsNullOrEmpty(id) || !ShopCatalog.Exists(cat, id)) { issues.Add(name + " unknown id"); continue; }
                if (result.Contains(id)) { issues.Add(name + " duplicate"); continue; }
                result.Add(id);
            }
            string def = ShopCatalog.DefaultId(cat);
            if (!result.Contains(def)) { result.Insert(0, def); }
            return result;
        }
    }
}
