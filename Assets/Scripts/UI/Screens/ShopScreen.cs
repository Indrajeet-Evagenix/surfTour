using SurfTour.Config;
using SurfTour.Shop;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>Riders and boards tabs, preview, buy and equip (design 14, 15.2).</summary>
    public sealed class ShopScreen : ScreenBase
    {
        ShopCategory tab = ShopCategory.Rider;
        int selected;
        ShopItemCard[] cards;
        UIButton ridersTab, boardsTab, action;
        Text coins;
        RawImage preview;
        ShopPreviewStage stage;

        protected override void BuildContent(Transform fullBleed)
        {
            MakeBackdrop(fullBleed, new Color(0.12f, 0.07f, 0.04f, 0.92f));
            var title = ui.Text(rect, "Title", "SHOP", 100, DesertPalette.UiGold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(600, 120));
            var back = ui.Button(rect, "Back", "BACK", new Vector2(200, 110), DesertPalette.UiSecondary, () => ctx.uiRoot.ShowMenuSub(MenuSub.Main), 44);
            UIFactory.Place(back.rect, new Vector2(0f, 1f), new Vector2(130, -110), new Vector2(200, 110));
            coins = ui.CoinPill(rect, new Vector2(1f, 1f), new Vector2(-180, -110));

            preview = ui.RawImage(rect, "Preview");
            UIFactory.Place(preview.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -560), new Vector2(700, 700));

            ridersTab = ui.Button(rect, "RidersTab", "RIDERS", new Vector2(400, 110), DesertPalette.UiPrimary, () => SetTab(ShopCategory.Rider), 50);
            UIFactory.Place(ridersTab.rect, new Vector2(0.5f, 1f), new Vector2(-210, -990), new Vector2(400, 110));
            boardsTab = ui.Button(rect, "BoardsTab", "BOARDS", new Vector2(400, 110), DesertPalette.UiSecondary, () => SetTab(ShopCategory.Board), 50);
            UIFactory.Place(boardsTab.rect, new Vector2(0.5f, 1f), new Vector2(210, -990), new Vector2(400, 110));

            var grid = UIFactory.Rect("Grid", rect);
            UIFactory.Place(grid, new Vector2(0.5f, 1f), new Vector2(0, -1520), new Vector2(940, 940));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(460, 300); g.spacing = new Vector2(20, 20);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 2;
            g.childAlignment = TextAnchor.UpperCenter;
            g.startAxis = GridLayoutGroup.Axis.Horizontal;
            int max = Mathf.Max(ShopCatalog.RiderCount, ShopCatalog.BoardCount);
            cards = new ShopItemCard[max];
            for (int i = 0; i < max; i++)
            {
                var cr = UIFactory.Rect("Item" + i, grid);
                cards[i] = cr.gameObject.AddComponent<ShopItemCard>();
                cards[i].Build(ui, i, OnCardTap);
            }
            // Scale the grid down so 3 rows fit beside the preview.
            grid.localScale = new Vector3(0.62f, 0.62f, 1f);
            grid.anchoredPosition = new Vector2(0, -1350);

            action = ui.Button(rect, "Action", "EQUIPPED", new Vector2(640, 150), DesertPalette.UiPrimary, OnAction, 60);
            UIFactory.Place(action.rect, new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(640, 150));
        }

        void EnsureStage()
        {
            if (stage != null) return;
            var go = new GameObject("ShopPreviewStage");
            go.transform.SetParent(ctx.root, false);
            stage = go.AddComponent<ShopPreviewStage>();
            stage.Init(ctx.visuals, ctx.materials);
            preview.texture = stage.Texture;
        }

        protected override void OnShow()
        {
            EnsureStage();
            stage.SetActive(true);
            SetTab(ShopCategory.Rider);
        }

        protected override void OnHide()
        {
            if (stage != null) stage.SetActive(false);
        }

        void SetTab(ShopCategory c)
        {
            tab = c;
            selected = IndexOf(c, ctx.shop.Equipped(c));
            ridersTab.image.color = c == ShopCategory.Rider ? (Color)DesertPalette.UiPrimary : (Color)DesertPalette.UiSecondary;
            boardsTab.image.color = c == ShopCategory.Board ? (Color)DesertPalette.UiPrimary : (Color)DesertPalette.UiSecondary;
            Refresh();
        }

        static int IndexOf(ShopCategory c, string id)
        {
            for (int i = 0; i < ShopCatalog.Count(c); i++) if (ShopCatalog.IdAt(c, i) == id) return i;
            return 0;
        }

        void OnCardTap(int i) { selected = i; Refresh(); }

        void Refresh()
        {
            int n = ShopCatalog.Count(tab);
            int bal = ctx.wallet.Balance;
            coins.text = bal.ToString();
            for (int i = 0; i < cards.Length; i++)
            {
                bool on = i < n;
                cards[i].gameObject.SetActive(on);
                if (!on) continue;
                string id = ShopCatalog.IdAt(tab, i);
                int price = ShopCatalog.PriceAt(tab, i);
                string state; Color sc;
                if (ctx.shop.IsEquipped(tab, id)) { state = "EQUIPPED"; sc = DesertPalette.UiGold; }
                else if (ctx.shop.IsOwned(tab, id)) { state = "OWNED"; sc = Color.white; }
                else { state = price + " COINS"; sc = bal >= price ? (Color)DesertPalette.UiGold : (Color)DesertPalette.UiRed; }
                Color32 a, b, c;
                if (tab == ShopCategory.Rider) { var r = ShopCatalog.RiderAt(i); a = r.outfit; b = r.scarf; c = r.trim; }
                else { var bd = ShopCatalog.BoardAt(i); a = bd.deck; b = bd.stripe; c = bd.deck; }
                cards[i].Set(ShopCatalog.NameAt(tab, i), a, b, c, state, sc, i == selected);
            }

            string sel = ShopCatalog.IdAt(tab, selected);
            if (ctx.shop.IsEquipped(tab, sel)) { action.SetLabel("EQUIPPED"); action.Interactable = false; }
            else if (ctx.shop.IsOwned(tab, sel)) { action.SetLabel("EQUIP"); action.Interactable = true; }
            else { action.SetLabel("BUY " + ShopCatalog.PriceAt(tab, selected)); action.Interactable = true; }

            if (stage != null)
            {
                var rider = tab == ShopCategory.Rider ? ShopCatalog.RiderAt(selected) : ShopCatalog.FindRider(ctx.shop.Equipped(ShopCategory.Rider));
                var board = tab == ShopCategory.Board ? ShopCatalog.BoardAt(selected) : ShopCatalog.FindBoard(ctx.shop.Equipped(ShopCategory.Board));
                stage.Show(rider, board);
            }
        }

        void OnAction()
        {
            string id = ShopCatalog.IdAt(tab, selected);
            if (ctx.shop.IsOwned(tab, id)) { ctx.shop.TryEquip(tab, id); Refresh(); return; }
            var r = ctx.shop.TryPurchase(tab, id);
            if (r == PurchaseResult.InsufficientCoins) ctx.uiRoot.ShowToast("Not enough coins");
            Refresh();
        }

        public override void Tick(float udt) { if (stage != null) stage.Tick(udt); }

        public override bool OnBack() { ctx.uiRoot.ShowMenuSub(MenuSub.Main); return true; }
    }
}
