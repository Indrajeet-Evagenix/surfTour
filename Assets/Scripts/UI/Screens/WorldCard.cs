using SurfTour.Config;
using SurfTour.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>One world card. Locked cards pulse a COMING SOON badge (ticked by WorldSelectScreen).</summary>
    public sealed class WorldCard : MonoBehaviour
    {
        public const string ComingSoonToast = "Coming soon! Keep surfing to be ready.";
        const float CardW = 960f, CardH = 440f;

        WorldDefinition def;
        RectTransform badge;
        Image badgeImg;
        Text best;
        GameContext ctx;

        public void Build(GameContext c, UIFactory ui, WorldDefinition d)
        {
            ctx = c; def = d;
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(CardW, CardH);
            var le = gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = CardW; le.preferredHeight = CardH;

            // card background doubles as the button target
            var bgImg = gameObject.AddComponent<Image>();
            bgImg.sprite = ui.rounded; bgImg.type = Image.Type.Sliced; bgImg.color = new Color(0, 0, 0, 0.35f);
            var mask = gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true;
            var btn = gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            btn.onClick.AddListener(OnTap);
            gameObject.AddComponent<PressScale>();

            var tex = ctx.textures.WorldPreview(d);
            var raw = ui.RawImage(rt, "Preview");
            UIFactory.Stretch(raw.rectTransform);
            raw.texture = tex;
            raw.uvRect = AspectFill(tex.width, tex.height, CardW / CardH);

            var strip = ui.Image(rt, "Strip", new Color(0f, 0f, 0f, 0.5f));
            strip.rectTransform.anchorMin = new Vector2(0, 0); strip.rectTransform.anchorMax = new Vector2(1, 0);
            strip.rectTransform.pivot = new Vector2(0.5f, 0f);
            strip.rectTransform.sizeDelta = new Vector2(0, 170); strip.rectTransform.anchoredPosition = Vector2.zero;

            var nameText = ui.Text(rt, "Name", d.displayName.ToUpperInvariant(), 70, Color.white, TextAnchor.MiddleLeft);
            UIFactory.Place(nameText.rectTransform, new Vector2(0f, 0f), new Vector2(480, 115), new Vector2(880, 90));
            var tag = ui.Text(rt, "Tagline", d.tagline, 36, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleLeft, false);
            UIFactory.Place(tag.rectTransform, new Vector2(0f, 0f), new Vector2(480, 50), new Vector2(880, 60));

            if (d.isPlayable)
            {
                best = ui.Text(rt, "Best", "", 40, DesertPalette.UiGold, TextAnchor.MiddleRight);
                UIFactory.Place(best.rectTransform, new Vector2(1f, 1f), new Vector2(-180, -50), new Vector2(320, 60));
                var play = ui.Panel(rt, "PlayBadge", DesertPalette.UiPrimary);
                UIFactory.Place(play.rectTransform, new Vector2(1f, 0f), new Vector2(-140, 100), new Vector2(220, 100));
                var pl = ui.Text(play.rectTransform, "Label", "PLAY", 50, Color.white);
                UIFactory.Stretch(pl.rectTransform);
            }
            else
            {
                var dim = ui.Image(rt, "Lock Overlay", new Color(0f, 0f, 0f, 0.55f));
                UIFactory.Stretch(dim.rectTransform);
                // lock icon: rounded body plus a shackle of 3 thin rects
                var lockRoot = UIFactory.Rect("Lock", rt);
                UIFactory.Place(lockRoot, new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(160, 200));
                var bodyImg = ui.Panel(lockRoot, "Body", new Color(0.95f, 0.95f, 0.95f));
                UIFactory.Place(bodyImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(120, 100));
                var l = ui.Image(lockRoot, "ShackleL", new Color(0.95f, 0.95f, 0.95f));
                UIFactory.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-40, 35), new Vector2(16, 70));
                var r = ui.Image(lockRoot, "ShackleR", new Color(0.95f, 0.95f, 0.95f));
                UIFactory.Place(r.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(40, 35), new Vector2(16, 70));
                var top = ui.Image(lockRoot, "ShackleTop", new Color(0.95f, 0.95f, 0.95f));
                UIFactory.Place(top.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 66), new Vector2(96, 16));
                var hole = ui.Image(bodyImg.rectTransform, "Keyhole", new Color(0.2f, 0.2f, 0.2f), ui.circle);
                UIFactory.Place(hole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(26, 26));

                badgeImg = ui.Panel(rt, "ComingSoon", DesertPalette.UiGold);
                badge = badgeImg.rectTransform;
                UIFactory.Place(badge, new Vector2(1f, 1f), new Vector2(-190, -70), new Vector2(330, 80));
                badge.localRotation = Quaternion.Euler(0, 0, -8f);
                var bl = ui.Text(badge, "Label", "COMING SOON", 40, DesertPalette.UiOutline, TextAnchor.MiddleCenter, true, false);
                UIFactory.Stretch(bl.rectTransform);
            }
        }

        static Rect AspectFill(int texW, int texH, float cardAspect)
        {
            if (texW <= 0 || texH <= 0) return new Rect(0, 0, 1, 1);
            float texAspect = texW / (float)texH;
            if (texAspect > cardAspect) { float w = cardAspect / texAspect; return new Rect((1f - w) * 0.5f, 0f, w, 1f); }
            float h = texAspect / cardAspect;
            return new Rect(0f, (1f - h) * 0.5f, 1f, h);
        }

        public void Refresh()
        {
            if (best != null) best.text = "BEST " + ctx.save.Data.bestScore;
        }

        public void TickPulse(float t)
        {
            if (badge == null) return;
            float s = 1f + 0.06f * Mathf.Sin(t * 4f);
            badge.localScale = new Vector3(s, s, 1f);
            var c = (Color)DesertPalette.UiGold;
            c.a = 0.85f + 0.15f * Mathf.Sin(t * 6f);
            badgeImg.color = c;
        }

        void OnTap()
        {
            ctx.audio.Play(Sfx.Button);
            if (!def.isPlayable) { ctx.uiRoot.ShowToast(ComingSoonToast); return; }
            ctx.controller.TryStartRun(def.id);
        }
    }
}
