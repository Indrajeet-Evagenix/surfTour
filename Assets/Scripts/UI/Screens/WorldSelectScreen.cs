using SurfTour.Config;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    public sealed class WorldSelectScreen : ScreenBase
    {
        WorldCard[] cards;
        float clock;
        ScrollRect scroll;

        protected override void BuildContent(Transform fullBleed)
        {
            MakeBackdrop(fullBleed, new Color(0.12f, 0.07f, 0.04f, 0.88f));
            var header = ui.Text(rect, "Header", "WORLD TOUR", 90, DesertPalette.UiGold);
            UIFactory.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(800, 120));
            var back = ui.Button(rect, "Back", "BACK", new Vector2(200, 110), DesertPalette.UiSecondary, () => ctx.uiRoot.ShowMenuSub(MenuSub.Main), 44);
            UIFactory.Place(back.rect, new Vector2(0f, 1f), new Vector2(130, -110), new Vector2(200, 110));

            var view = UIFactory.Rect("Scroll", rect);
            view.anchorMin = new Vector2(0, 0); view.anchorMax = new Vector2(1, 1);
            view.offsetMin = new Vector2(0, 40); view.offsetMax = new Vector2(0, -210);
            var viewImg = view.gameObject.AddComponent<Image>();
            viewImg.color = new Color(1, 1, 1, 0.004f);
            view.gameObject.AddComponent<RectMask2D>();
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;

            var content = UIFactory.Rect("Content", view);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 40; layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false; layout.childControlHeight = false;
            layout.childForceExpandWidth = false; layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(0, 0, 20, 40);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = view;

            cards = new WorldCard[WorldCatalog.Count];
            for (int i = 0; i < WorldCatalog.Count; i++)
            {
                var cr = UIFactory.Rect("Card_" + WorldCatalog.Get(i).id, content);
                var card = cr.gameObject.AddComponent<WorldCard>();
                card.Build(ctx, ui, WorldCatalog.Get(i));
                cards[i] = card;
            }
        }

        protected override void OnShow()
        {
            for (int i = 0; i < cards.Length; i++) cards[i].Refresh();
            scroll.verticalNormalizedPosition = 1f;
        }

        public override void Tick(float udt)
        {
            clock += udt;
            for (int i = 0; i < cards.Length; i++) cards[i].TickPulse(clock);
        }

        public override bool OnBack() { ctx.uiRoot.ShowMenuSub(MenuSub.Main); return true; }
    }
}
