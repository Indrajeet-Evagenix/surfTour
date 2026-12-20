using SurfTour.Ads;
using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Shop;
using UnityEngine;

namespace SurfTour.Gameplay
{
    /// <summary>Revive offers, costs, stale-reward guard and the pure restore (design 7).</summary>
    public sealed class ReviveService
    {
        readonly ReviveTuning t;

        public ReviveService(ReviveTuning t) { this.t = t; }

        public float OfferSeconds => t.offerSeconds;

        public bool CanAdRevive(RunSession s, IAdService ads) => s != null && ads != null && !s.adReviveUsed && ads.IsRewardedReady;

        public int CoinReviveCost(RunSession s) => t.coinBaseCost << Mathf.Clamp(s.coinRevivesUsed, 0, 16);

        public bool CanCoinRevive(RunSession s, Wallet w)
            => s != null && w != null && s.coinRevivesUsed < t.maxCoinRevives && w.Balance >= CoinReviveCost(s);

        public bool AdOfferAvailable(RunSession s, IAdService ads)
            => s != null && ads != null && !s.adReviveUsed && (ads.IsRewardedReady || ads.IsLoadingRewarded);

        public bool HasAnyOffer(RunSession s, Wallet w, IAdService ads) => AdOfferAvailable(s, ads) || CanCoinRevive(s, w);

        public static bool CanGrantAdRevive(GameState state, RunSession issuedFor, RunSession current)
            => state == GameState.ReviveOffer && issuedFor != null && ReferenceEquals(issuedFor, current) && !current.Ended && !current.adReviveUsed;

        public static bool CanGrantDoubleCoins(GameState state, RunSession issuedFor, RunSession current)
            => state == GameState.GameOver && issuedFor != null && ReferenceEquals(issuedFor, current) && !current.doubleCoinsUsed;

        public bool TryPayCoinRevive(RunSession s, Wallet w)
        {
            if (s == null || w == null || s.coinRevivesUsed >= t.maxCoinRevives) return false;
            if (!w.TrySpend(CoinReviveCost(s))) return false;
            s.coinRevivesUsed++;
            return true;
        }

        public void Apply(ref RiderState st, RunSession session, float baseSpeed, out float clearFrom, out float clearTo)
        {
            st.s = st.sPrev = Mathf.Max(session.runStartS, session.crashS - t.rewindMeters);
            st.theta = st.thetaTarget = Mathf.Clamp(session.lastGroundedTheta, -50f, 50f);
            st.thetaVel = 0f;
            st.h = st.vh = 0f;
            st.grounded = true;
            st.crashed = false;
            st.tumbleTimer = 0f;
            st.tumbleDoneRaised = false;
            st.flipAngle = 0f; st.flipAutoRemaining = 0f; st.airTime = 0f;
            st.holdSpinning = false; st.flipTouchArmed = false;
            st.boost = 0f;
            st.speed = t.restartSpeedFactor * baseSpeed;
            st.invulnTimer = t.invulnSeconds;
            clearFrom = st.s - 2f;
            clearTo = st.s + t.clearAhead;
        }
    }
}
