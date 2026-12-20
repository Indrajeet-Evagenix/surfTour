using System;
using System.Collections.Generic;
using NUnit.Framework;
using SurfTour.Save;
using UnityEngine.TestTools;

namespace SurfTour.Tests
{
    public class SaveSerializerTests
    {
        [Test]
        public void RoundTrip()
        {
            var d = SaveData.CreateDefault();
            d.totalCoins = 1234; d.bestScore = 99; d.bestDistance = 50;
            d.ownedRiders.Add("nomad"); d.equippedRider = "nomad";
            d.settings.music = false; d.ads.lifetimeRuns = 4; d.stats.totalFlips = 7; d.firstRunHintsShown = 2;
            var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(d), out var issues);
            Assert.AreEqual(0, issues.Count, string.Join(",", issues));
            Assert.AreEqual(SaveSerializer.Serialize(d), SaveSerializer.Serialize(back));
        }

        [Test]
        public void V0Migrates()
        {
            var d = SaveSerializer.Deserialize("{\"totalCoins\":5}", out _);
            Assert.AreEqual(1, d.version);
            Assert.AreEqual(5, d.totalCoins);
            Assert.IsTrue(d.settings.sound && d.settings.music && d.settings.haptics);
            var e = SaveSerializer.Deserialize("{}", out var issues);
            Assert.AreEqual(1, e.version);
            Assert.IsTrue(issues.Contains("migrated v0 to v1"));
        }

        [Test]
        public void NewerVersionLoads()
        {
            var d = SaveSerializer.Deserialize("{\"version\":9,\"totalCoins\":3}", out var issues);
            Assert.AreEqual(3, d.totalCoins);
            Assert.IsTrue(issues.Contains("save from newer version"));
        }

        [Test]
        public void SanitizeRules()
        {
            var json = "{\"version\":1,\"totalCoins\":-5,\"bestScore\":-1,\"equippedRider\":\"pharaoh\",\"equippedBoard\":\"ghost\",\"lastWorld\":\"lava\",\"ownedRiders\":[\"nomad\",\"nomad\",\"bogus\"]}";
            var d = SaveSerializer.Deserialize(json, out var issues);
            Assert.AreEqual(0, d.totalCoins);
            Assert.AreEqual(0, d.bestScore);
            Assert.AreEqual("explorer", d.equippedRider);
            Assert.AreEqual("plank", d.equippedBoard);
            Assert.AreEqual("sand", d.lastWorld);
            CollectionAssert.AreEquivalent(new[] { "explorer", "nomad" }, d.ownedRiders);
            Assert.Greater(issues.Count, 0);
        }

        [Test]
        public void OwnedListTruncatedTo64()
        {
            var d = SaveData.CreateDefault();
            d.ownedBoards = new List<string>();
            for (int i = 0; i < 100; i++) d.ownedBoards.Add(i < 70 ? "plank" : "obsidian");
            var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(d), out var issues);
            Assert.IsTrue(issues.Contains("ownedBoards truncated"));
            CollectionAssert.AreEquivalent(new[] { "plank" }, back.ownedBoards, "obsidian entries were past the cap");
        }

        [Test]
        public void BadInputThrows()
        {
            Assert.Throws<FormatException>(() => SaveSerializer.Deserialize("  ", out _));
            Assert.Catch(() => SaveSerializer.Deserialize("{not json", out _));
        }

        [Test]
        public void DefaultVersion() { Assert.AreEqual(1, SaveData.CreateDefault().version); }
    }

    public class SaveStoreTests
    {
        [SetUp] public void Ignore() { LogAssert.ignoreFailingMessages = true; }
        [TearDown] public void Restore() { LogAssert.ignoreFailingMessages = false; }

        static string Json(int coins) { var d = SaveData.CreateDefault(); d.totalCoins = coins; return SaveSerializer.Serialize(d); }

        [Test]
        public void MissingGivesDefaults()
        {
            var store = new SaveStore(new FakeSaveStorage());
            var d = store.Load(out bool rewrite);
            Assert.AreEqual(0, d.totalCoins); Assert.IsFalse(rewrite);
        }

        [Test]
        public void CorruptMainUsesBakAndKeepsIt()
        {
            var fs = new FakeSaveStorage();
            fs.Files[SaveStore.Main] = "{corrupt";
            fs.Files[SaveStore.Bak] = Json(77);
            var store = new SaveStore(fs);
            var d = store.Load(out bool rewrite);
            Assert.AreEqual(77, d.totalCoins); Assert.IsTrue(rewrite);
            d.totalCoins = 80;
            Assert.IsTrue(store.Write(d));
            Assert.AreEqual(Json(77), fs.Files[SaveStore.Bak], "bak not overwritten by corrupt main");
            Assert.AreEqual(80, SaveSerializer.Deserialize(fs.Files[SaveStore.Main], out _).totalCoins);
        }

        [Test]
        public void CorruptMainAndBakGiveDefaults()
        {
            var fs = new FakeSaveStorage();
            fs.Files[SaveStore.Main] = "{x"; fs.Files[SaveStore.Bak] = "{y";
            var d = new SaveStore(fs).Load(out bool rewrite);
            Assert.AreEqual(0, d.totalCoins); Assert.IsTrue(rewrite);
        }

        [Test]
        public void RecoversFromTmp()
        {
            var fs = new FakeSaveStorage();
            fs.Files[SaveStore.Tmp] = Json(12);
            var d = new SaveStore(fs).Load(out bool rewrite);
            Assert.AreEqual(12, d.totalCoins); Assert.IsTrue(rewrite);
        }

        [Test]
        public void GoodWriteBacksUpPrevious()
        {
            var fs = new FakeSaveStorage();
            fs.Files[SaveStore.Main] = Json(5);
            var store = new SaveStore(fs);
            var d = store.Load(out _);
            d.totalCoins = 6;
            Assert.IsTrue(store.Write(d));
            Assert.AreEqual(Json(5), fs.Files[SaveStore.Bak]);
            Assert.IsFalse(fs.Files.ContainsKey(SaveStore.Tmp));
        }

        [Test]
        public void ThrowingWriteKeepsDirty()
        {
            LogAssert.ignoreFailingMessages = true; // the first write failure is logged as an Error by design
            var fs = new FakeSaveStorage { ThrowOn = "WriteAllText" };
            var mgr = new SaveManager(new SaveStore(fs));
            mgr.MarkDirty();
            Assert.IsFalse(mgr.SaveNow());
            Assert.IsTrue(mgr.Dirty);
            fs.ThrowOn = null;
            Assert.IsTrue(mgr.SaveNow());
            Assert.IsFalse(mgr.Dirty);
        }
    }
}
