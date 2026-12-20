using SurfTour.Config;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    public sealed class MainMenuScreen : ScreenBase
    {
        Text coins, best;

        protected override void BuildContent(Transform fullBleed)
        {
            var title = ui.Text(rect, "Title", "SURF TOUR", 150, DesertPalette.UiGold);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -420), new Vector2(1000, 200));
            var outline = title.GetComponent<Outline>();
            if (outline != null) outline.effectDistance = new Vector2(5f, -5f);
            var sub = ui.Text(rect, "Subtitle", "WORLD TOUR - DESERT RUINS", 44, Color.white);
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -540), new Vector2(1000, 70));

            coins = ui.CoinPill(rect, new Vector2(1f, 1f), new Vector2(-180, -90));
            var set = ui.Button(rect, "Settings", "SET", new Vector2(150, 110), DesertPalette.UiSecondary, () => ctx.uiRoot.ShowMenuSub(MenuSub.Settings), 46);
            UIFactory.Place(set.rect, new Vector2(0f, 1f), new Vector2(110, -90), new Vector2(150, 110));

            var play = ui.Button(rect, "Play", "PLAY", new Vector2(720, 200), DesertPalette.UiPrimary, OnPlay, 90);
            UIFactory.Place(play.rect, new Vector2(0.5f, 0f), new Vector2(0, 700), new Vector2(720, 200));
            var worlds = ui.Button(rect, "Worlds", "WORLDS", new Vector2(340, 150), DesertPalette.UiSecondary, () => ctx.uiRoot.ShowMenuSub(MenuSub.Worlds), 56);
            UIFactory.Place(worlds.rect, new Vector2(0.5f, 0f), new Vector2(-190, 480), new Vector2(340, 150));
            var shop = ui.Button(rect, "Shop", "SHOP", new Vector2(340, 150), DesertPalette.UiSecondary, () => ctx.uiRoot.ShowMenuSub(MenuSub.Shop), 56);
            UIFactory.Place(shop.rect, new Vector2(0.5f, 0f), new Vector2(190, 480), new Vector2(340, 150));

            best = ui.Text(rect, "Best", "BEST 0", 56, Color.white);
            UIFactory.Place(best.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 300), new Vector2(800, 80));
        }

        void OnPlay()
        {
            string world = ctx.save.Data.lastWorld;
            if (!ctx.controller.TryStartRun(world)) ctx.controller.TryStartRun(WorldCatalog.SandId);
        }

        protected override void OnShow()
        {
            coins.text = ctx.wallet.Balance.ToString();
            best.text = "BEST " + ctx.save.Data.bestScore;
        }

        public override void Tick(float udt)
        {
            // keep the pill in sync when coins change in sub-screens
            int b = ctx.wallet.Balance;
            if (coins.text.Length == 0 || lastShown != b) { lastShown = b; coins.text = b.ToString(); }
        }

        int lastShown = -1;

        public override bool OnBack() => true; // nothing on the main menu
    }
}
