using System;
using System.Collections.Generic;
using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Save;

namespace SurfTour.Shop
{
    public enum PurchaseResult { Success, NotFound, AlreadyOwned, InsufficientCoins }

    /// <summary>Purchase and equip rules (design 14.2).</summary>
    public sealed class ShopService
    {
        readonly SaveManager save;
        readonly Wallet wallet;

        public event Action<ShopCategory> EquipChanged;

        public ShopService(SaveManager save, Wallet wallet) { this.save = save; this.wallet = wallet; }

        List<string> Owned(ShopCategory c) => c == ShopCategory.Rider ? save.Data.ownedRiders : save.Data.ownedBoards;

        public bool IsOwned(ShopCategory c, string id) => !string.IsNullOrEmpty(id) && Owned(c).Contains(id);

        public string Equipped(ShopCategory c) => c == ShopCategory.Rider ? save.Data.equippedRider : save.Data.equippedBoard;

        public bool IsEquipped(ShopCategory c, string id) => string.Equals(Equipped(c), id, StringComparison.Ordinal);

        public PurchaseResult TryPurchase(ShopCategory c, string id)
        {
            if (string.IsNullOrEmpty(id) || !ShopCatalog.TryGetPrice(c, id, out int price))
            {
                GameLog.Warn("Purchase of unknown item '" + id + "'");
                return PurchaseResult.NotFound;
            }
            if (IsOwned(c, id)) return PurchaseResult.AlreadyOwned;
            if (!wallet.TrySpend(price)) return PurchaseResult.InsufficientCoins;
            Owned(c).Add(id);
            SetEquipped(c, id);
            save.MarkDirty();
            save.SaveNow();
            EquipChanged?.Invoke(c);
            return PurchaseResult.Success;
        }

        public bool TryEquip(ShopCategory c, string id)
        {
            if (!IsOwned(c, id)) return false;
            SetEquipped(c, id);
            save.MarkDirty();
            save.SaveNow();
            EquipChanged?.Invoke(c);
            return true;
        }

        void SetEquipped(ShopCategory c, string id)
        {
            if (c == ShopCategory.Rider) save.Data.equippedRider = id; else save.Data.equippedBoard = id;
        }
    }
}
