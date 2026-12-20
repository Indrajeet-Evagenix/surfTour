using System;
using NUnit.Framework;
using SurfTour.Ads;
using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Gameplay;
using SurfTour.Save;
using SurfTour.Shop;
using UnityEngine.TestTools;

namespace SurfTour.Tests
{
    sealed class FakeAds : IAdService
    {
        public bool ready, loading, interstitial, showing;
        public void Initialize() { }
        public bool IsRewardedReady => ready;
        public bool IsLoadingRewarded => loading;
        public bool IsInterstitialReady => interstitial;
        public bool IsShowing => showing;
        public void ShowRewarded(Action onReward, Action<string> onFail) { if (ready) onReward(); else onFail("not_ready"); }
        public void ShowInterstitial(Action<bool> onClosed) { onClosed(interstitial); }
    }

    public class ScoreKeeperTests
    {
        [Test]
        public void TotalsAndCombo()
        {
            var t = TestUtil.Tuning();
            var k = new ScoreKeeper(t.score);
            k.SetMaxDistance(123.9f);
            k.OnCoin(); k.OnCoin();
            Assert.AreEqual(123 + 20, k.Total);
            k.OnFlipLanding(1, false, 0f);   // x1
            k.OnFlipLanding(1, true, 2f);    // x2 + perfect
            k.OnFlipLanding(2, false, 4f);   // x3
            Assert.AreEqual(3, k.Chain);
            long flips = 150 + (300 + 100) + 2 * 150 * 3;
            Assert.AreEqual(flips, k.FlipPoints);
            for (int i = 0; i < 5; i++) k.OnFlipLanding(1, false, 5f + i);
            Assert.AreEqual(5, k.Multiplier, "capped at 5");
            k.OnFlipLanding(1, false, 100f);
            Assert.AreEqual(1, k.Chain, "window expired");
            k.OnFlipLanding(1, false, 101f);
            k.ResetCombo();
            k.OnFlipLanding(1, false, 102f);
            Assert.AreEqual(1, k.Chain);
        }

        [Test]
        public void Labels()
        {
            Assert.AreEqual("FLIP!", ScoreKeeper.FlipLabel(1));
            Assert.AreEqual("FLIP x3!", ScoreKeeper.FlipLabel(3));
            Assert.AreEqual("FLIP x9+!", ScoreKeeper.FlipLabel(12));
            Assert.AreEqual("COMBO x5", ScoreKeeper.ComboLabel(9));
            Assert.AreEqual("", ScoreKeeper.ComboLabel(1));
        }
    }

    public class ReviveServiceTests
    {
        GameTuning t; ReviveService rs; SaveManager save; Wallet wallet; RunSession s; FakeAds ads;

        [SetUp]
        public void Setup()
        {
            t = TestUtil.Tuning(); rs = new ReviveService(t.revive);
            save = new SaveManager(SaveData.CreateDefault()); wallet = new Wallet(save);
            s = new RunSession("sand", 1); ads = new FakeAds();
        }

        [Test]
        public void AdOfferRules()
        {
            Assert.IsFalse(rs.HasAnyOffer(s, wallet, ads), "no ad, no coins");
            ads.loading = true;
            Assert.IsTrue(rs.AdOfferAvailable(s, ads));
            Assert.IsFalse(rs.CanAdRevive(s, ads));
            ads.loading = false; ads.ready = true;
            Assert.IsTrue(rs.CanAdRevive(s, ads));
            s.adReviveUsed = true;
            Assert.IsFalse(rs.AdOfferAvailable(s, ads));
        }

        [Test]
        public void CoinCostEscalatesAndLimits()
        {
            wallet.Add(1000);
            Assert.AreEqual(100, rs.CoinReviveCost(s));
            Assert.IsTrue(rs.TryPayCoinRevive(s, wallet));
            Assert.AreEqual(900, wallet.Balance);
            Assert.AreEqual(200, rs.CoinReviveCost(s));
            Assert.IsTrue(rs.TryPayCoinRevive(s, wallet));
            Assert.AreEqual(700, wallet.Balance);
            Assert.IsFalse(rs.CanCoinRevive(s, wallet));
            Assert.IsFalse(rs.TryPayCoinRevive(s, wallet));
            Assert.AreEqual(700, wallet.Balance);
        }

        [Test]
        public void UnaffordableHasNoOffer()
        {
            wallet.Add(99);
            Assert.IsFalse(rs.CanCoinRevive(s, wallet));
            Assert.IsFalse(rs.HasAnyOffer(s, wallet, ads));
        }

        [Test]
        public void StaleGrantGuard()
        {
            Assert.IsTrue(ReviveService.CanGrantAdRevive(GameState.ReviveOffer, s, s));
            Assert.IsFalse(ReviveService.CanGrantAdRevive(GameState.GameOver, s, s));
            Assert.IsFalse(ReviveService.CanGrantAdRevive(GameState.ReviveOffer, s, new RunSession("sand", 2)));
            s.adReviveUsed = true;
            Assert.IsFalse(ReviveService.CanGrantAdRevive(GameState.ReviveOffer, s, s));
            s.adReviveUsed = false; s.Ended = true;
            Assert.IsFalse(ReviveService.CanGrantAdRevive(GameState.ReviveOffer, s, s));
            var g = new RunSession("sand", 3);
            Assert.IsTrue(ReviveService.CanGrantDoubleCoins(GameState.GameOver, g, g));
            g.doubleCoinsUsed = true;
            Assert.IsFalse(ReviveService.CanGrantDoubleCoins(GameState.GameOver, g, g));
        }

        [Test]
        public void ApplyRewindsAndProtects()
        {
            var st = RiderState.Parked(300f);
            st.h = 2f; st.grounded = false; st.crashed = true; st.flipAngle = 100f; st.boost = 5f;
            s.crashS = 300f; s.lastGroundedTheta = 60f; s.coinsThisRun = 7;
            rs.Apply(ref st, s, 20f, out float from, out float to);
            Assert.AreEqual(290f, st.s); Assert.AreEqual(290f, st.sPrev);
            Assert.AreEqual(50f, st.theta); Assert.IsTrue(st.grounded); Assert.IsFalse(st.crashed);
            Assert.AreEqual(0f, st.h); Assert.AreEqual(0f, st.flipAngle); Assert.AreEqual(0f, st.boost);
            Assert.AreEqual(2.5f, st.invulnTimer); Assert.AreEqual(12f, st.speed, 1e-4f);
            Assert.AreEqual(288f, from); Assert.AreEqual(340f, to);
            Assert.AreEqual(7, s.coinsThisRun);

            s.crashS = 10f;
            rs.Apply(ref st, s, 20f, out _, out _);
            Assert.AreEqual(RunSession.RunStartS, st.s, "clamped at run start");
        }
    }

    public class AdPacingPolicyTests
    {
        [Test]
        public void Schedule()
        {
            var t = TestUtil.Tuning().ads;
            var c = new AdCounters();
            int shown = 0;
            var showRuns = new System.Collections.Generic.List<int>();
            for (int run = 1; run <= 7; run++)
            {
                c.lifetimeRuns++; c.runsSinceInterstitial++;
                if (AdPacingPolicy.ShouldShowInterstitial(c, false, true, t)) { shown++; showRuns.Add(run); c.runsSinceInterstitial = 0; }
            }
            CollectionAssert.AreEqual(new[] { 3, 6 }, showRuns);
        }

        [Test]
        public void SkipsWhenWatchedOrNotReady()
        {
            var t = TestUtil.Tuning().ads;
            var c = new AdCounters { lifetimeRuns = 5, runsSinceInterstitial = 5 };
            Assert.IsFalse(AdPacingPolicy.ShouldShowInterstitial(c, true, true, t));
            Assert.IsFalse(AdPacingPolicy.ShouldShowInterstitial(c, false, false, t));
            Assert.AreEqual(5, c.runsSinceInterstitial, "not ready does not reset");
            Assert.IsTrue(AdPacingPolicy.ShouldShowInterstitial(c, false, true, t));
            var early = new AdCounters { lifetimeRuns = 2, runsSinceInterstitial = 2 };
            Assert.IsFalse(AdPacingPolicy.ShouldShowInterstitial(early, false, true, t));
        }
    }

    public class WalletTests
    {
        [Test]
        public void NeverNegativeUnderRandomOps()
        {
            LogAssert.ignoreFailingMessages = true;
            var save = new SaveManager(SaveData.CreateDefault());
            var w = new Wallet(save);
            var rng = new Random(123);
            long model = 0;
            int[] amounts = { 0, 1, 5, 100, -1, -500, int.MaxValue, int.MinValue, 1000000 };
            for (int i = 0; i < 10000; i++)
            {
                int a = amounts[rng.Next(amounts.Length)];
                if (rng.Next(2) == 0)
                {
                    w.Add(a);
                    if (a > 0) model = Math.Min(model + a, int.MaxValue);
                }
                else
                {
                    bool ok = w.TrySpend(a);
                    bool expect = a >= 0 && a <= model;
                    Assert.AreEqual(expect, ok);
                    if (ok) model -= a;
                }
                Assert.GreaterOrEqual(w.Balance, 0);
                Assert.AreEqual(model, w.Balance);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        [Test]
        public void SatAdd()
        {
            Assert.AreEqual(int.MaxValue, Wallet.SatAdd(int.MaxValue - 1, 10));
            Assert.AreEqual(5, Wallet.SatAdd(5, 0));
            Assert.AreEqual(5, Wallet.SatAdd(5, -3));
        }
    }

    public class ShopServiceTests
    {
        SaveManager save; Wallet wallet; ShopService shop;

        [SetUp]
        public void Setup()
        {
            save = new SaveManager(SaveData.CreateDefault()); wallet = new Wallet(save); shop = new ShopService(save, wallet);
        }

        [Test]
        public void DefaultsOwnedAndEquipped()
        {
            Assert.IsTrue(shop.IsOwned(ShopCategory.Rider, "explorer"));
            Assert.IsTrue(shop.IsEquipped(ShopCategory.Board, "plank"));
        }

        [Test]
        public void PurchaseMatrix()
        {
            Assert.AreEqual(PurchaseResult.InsufficientCoins, shop.TryPurchase(ShopCategory.Rider, "nomad"));
            Assert.AreEqual(0, wallet.Balance);
            wallet.Add(600);
            Assert.AreEqual(PurchaseResult.Success, shop.TryPurchase(ShopCategory.Rider, "nomad"));
            Assert.AreEqual(100, wallet.Balance);
            Assert.IsTrue(shop.IsEquipped(ShopCategory.Rider, "nomad"));
            Assert.AreEqual(PurchaseResult.AlreadyOwned, shop.TryPurchase(ShopCategory.Rider, "nomad"));
            Assert.AreEqual(100, wallet.Balance);
            LogAssert.ignoreFailingMessages = true;
            Assert.AreEqual(PurchaseResult.NotFound, shop.TryPurchase(ShopCategory.Rider, "nope"));
            Assert.AreEqual(PurchaseResult.NotFound, shop.TryPurchase(ShopCategory.Board, null));
            LogAssert.ignoreFailingMessages = false;
        }

        [Test]
        public void EquipRequiresOwnership()
        {
            Assert.IsFalse(shop.TryEquip(ShopCategory.Board, "obsidian"));
            Assert.IsTrue(shop.TryEquip(ShopCategory.Rider, "explorer"));
        }
    }
}
