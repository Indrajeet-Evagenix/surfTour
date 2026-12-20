using SurfTour.Config;
using UnityEngine;

namespace SurfTour.Gameplay
{
    public struct CollisionHits
    {
        public bool obstacleHit; public int obstacleIndex;
        public bool rampHit; public int rampIndex; public float rampVh;
        public int coinCount; public int coin0, coin1, coin2, coin3;

        public void Clear() { obstacleHit = rampHit = false; obstacleIndex = rampIndex = -1; coinCount = 0; rampVh = 0f; }
        public int Coin(int i) => i == 0 ? coin0 : i == 1 ? coin1 : i == 2 ? coin2 : coin3;

        public void AddCoin(int slot)
        {
            switch (coinCount)
            {
                case 0: coin0 = slot; break;
                case 1: coin1 = slot; break;
                case 2: coin2 = slot; break;
                case 3: coin3 = slot; break;
                default: return;
            }
            coinCount++;
        }
    }

    /// <summary>Swept checks over [sPrev, s] in track space (design 6.2). Pure: writes only hits.</summary>
    public sealed class CollisionSystem
    {
        public const float MaxHalfLen = 3.0f;
        public const float Margin = 0.5f;

        readonly float radius, rHalfLen, rHalfWidth, coinVertical, rampVelSmall, rampVelBig;

        public CollisionSystem(GameTuning t)
        {
            radius = t.track.pipeRadius;
            rHalfLen = t.rider.halfLength;
            rHalfWidth = t.rider.halfWidth;
            coinVertical = t.spawn.coinPickupVertical;
            rampVelSmall = t.rider.rampVelSmall;
            rampVelBig = t.rider.rampVelBig;
        }

        public static float HeadMin(float sPrev) => sPrev - MaxHalfLen - Margin;

        bool Overlap(in RiderState st, in TrackObject o)
        {
            float a0 = st.sPrev - rHalfLen, a1 = st.s + rHalfLen;
            float b0 = o.s - o.halfLength, b1 = o.s + o.halfLength;
            if (a1 < b0 || b1 < a0) return false;
            float lat = radius * Mathf.Abs(st.theta - o.theta) * Mathf.Deg2Rad;
            return lat < o.halfWidth + rHalfWidth;
        }

        public void Query(in RiderState st, TrackObjectRing obstacles, TrackObjectRing coins, TrackObjectRing ramps, ref CollisionHits hits)
        {
            float lo = HeadMin(st.sPrev);
            float hi = st.s + MaxHalfLen + Margin;

            if (obstacles != null)
            {
                for (int i = obstacles.Head; i < obstacles.Count; i++)
                {
                    ref TrackObject o = ref obstacles.AtLogical(i);
                    if (o.s > hi) break;
                    if (!o.active || o.s < lo) continue;
                    if (!Overlap(st, o)) continue;
                    if (st.h < o.height && st.invulnTimer <= 0f)
                    {
                        hits.obstacleHit = true; hits.obstacleIndex = obstacles.Slot(i);
                        break;
                    }
                }
            }

            if (coins != null)
            {
                for (int i = coins.Head; i < coins.Count && hits.coinCount < 4; i++)
                {
                    ref TrackObject o = ref coins.AtLogical(i);
                    if (o.s > hi) break;
                    if (!o.active || o.s < lo) continue;
                    if (!Overlap(st, o)) continue;
                    if (Mathf.Abs(st.h - o.h) < coinVertical) hits.AddCoin(coins.Slot(i));
                }
            }

            if (ramps != null && st.grounded && !hits.rampHit)
            {
                for (int i = ramps.Head; i < ramps.Count; i++)
                {
                    ref TrackObject o = ref ramps.AtLogical(i);
                    if (o.s > hi) break;
                    if (!o.active || o.s < lo) continue;
                    float front = o.s - o.halfLength;
                    if (!(st.sPrev < front && front <= st.s)) continue;
                    float lat = radius * Mathf.Abs(st.theta - o.theta) * Mathf.Deg2Rad;
                    if (lat >= o.halfWidth + rHalfWidth) continue;
                    hits.rampHit = true; hits.rampIndex = ramps.Slot(i);
                    hits.rampVh = o.variant == 1 ? rampVelBig : rampVelSmall;
                    break;
                }
            }
        }
    }
}
