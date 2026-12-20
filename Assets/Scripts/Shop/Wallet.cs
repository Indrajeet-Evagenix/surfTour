using System;
using SurfTour.Core;
using SurfTour.Save;

namespace SurfTour.Shop
{
    /// <summary>The only owner of the coin balance (design 14.2). Never negative.</summary>
    public sealed class Wallet
    {
        readonly SaveManager save;

        public Wallet(SaveManager save) { this.save = save; }

        public int Balance => save.Data.totalCoins < 0 ? 0 : save.Data.totalCoins;

        public event Action<int> Changed;

        public static int SatAdd(int a, int b)
        {
            if (b <= 0) return a;
            return (int)Math.Min((long)a + b, int.MaxValue);
        }

        public void Add(int amount)
        {
            if (amount == 0) return;
            if (amount < 0) { GameLog.Warn("Wallet.Add ignored negative amount " + amount); return; }
            save.Data.totalCoins = SatAdd(Balance, amount);
            save.MarkDirty();
            Changed?.Invoke(Balance);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0) { GameLog.Warn("Wallet.TrySpend refused negative amount " + amount); return false; }
            if (amount == 0) return true;
            if (amount > Balance) return false;
            save.Data.totalCoins = Balance - amount;
            save.MarkDirty();
            Changed?.Invoke(Balance);
            return true;
        }
    }
}
