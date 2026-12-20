using SurfTour.Config;
using SurfTour.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>
    /// In-run HUD styled after the concept art: dark score and coin panels top-right, an orange combo banner,
    /// a progress bar toward the best distance at the top, a pause button top-left and a boost/speed gauge.
    /// Only the pause button is a raycast target.
    /// </summary>
    public sealed class HudScreen : ScreenBase
    {
        public const string HintText = "Drag to steer - Swipe up to jump - Hold in the air to flip";

        static readonly Color PanelDark = new Color(0.08f, 0.09f, 0.12f, 0.72f);
        static readonly Color BarBack = new Color(0.1f, 0.12f, 0.16f, 0.75f);
        static readonly Color32 BarOrange = DesertPalette.Hex(0xF5A623);
        static readonly Color32 BarHot = DesertPalette.Hex(0xF2521D);

        Text scoreText, coinText, distanceText, progressText, comboText, boostText, speedText, go, hint;
        Image progressFill, boostFill, boostGlow;
        RectTransform comboBanner, progressMarker;
        CanvasGroup hintGroup, comboGroup;
        float goTimer, hintTimer, comboTimer, sinceText = 1f;
        int lastScore = -1, lastCoins = -1, lastDist = -1, lastChain, lastSpeed = -1, lastPct = -1;
        float bestDistance;

        static readonly string[] ComboLabels = { "", "", "COMBO x2", "COMBO x3", "COMBO x4", "COMBO x5" };

        public ComboPopup Combo { get; private set; }

        protected override void BuildContent(Transform fullBleed)
        {
            // Pause button, top-left (round, dark)
            var pause = ui.Button(rect, "Pause", "II", new Vector2(120, 120), PanelDark, () => ctx.controller.PauseRun(), 56);
            pause.image.sprite = ui.circle; pause.image.type = Image.Type.Simple;
            UIFactory.Place(pause.rect, new Vector2(0f, 1f), new Vector2(95, -95), new Vector2(120, 120));

            // Progress bar toward the best distance, top-centre
            var barBg = ui.Panel(rect, "ProgressBg", BarBack);
            UIFactory.Place(barBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(40, -78), new Vector2(560, 40));
            var fillRt = UIFactory.Rect("ProgressFill", barBg.rectTransform);
            fillRt.anchorMin = new Vector2(0f, 0f); fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = new Vector2(6, 6); fillRt.offsetMax = new Vector2(-6, -6);
            progressFill = fillRt.gameObject.AddComponent<Image>();
            progressFill.sprite = ui.white; progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal; progressFill.fillAmount = 0f;
            progressFill.color = BarOrange; progressFill.raycastTarget = false;
            var pin = ui.Image(barBg.rectTransform, "Pin", BarHot, ui.circle);
            UIFactory.Place(pin.rectTransform, new Vector2(0f, 0.5f), new Vector2(-6, 0), new Vector2(54, 54));
            var markerImg = ui.Image(barBg.rectTransform, "Marker", Color.white);
            progressMarker = markerImg.rectTransform;
            progressMarker.anchorMin = progressMarker.anchorMax = new Vector2(0f, 0.5f);
            progressMarker.sizeDelta = new Vector2(10, 52);
            progressText = ui.Text(rect, "ProgressPct", "0%", 38, Color.white);
            UIFactory.Place(progressText.rectTransform, new Vector2(0.5f, 1f), new Vector2(40, -135), new Vector2(400, 54));

            // Score panel, top-right
            var scorePanel = ui.Panel(rect, "ScorePanel", PanelDark);
            UIFactory.Place(scorePanel.rectTransform, new Vector2(1f, 1f), new Vector2(-250, -215), new Vector2(480, 110));
            scoreText = ui.Text(scorePanel.rectTransform, "Score", "SCORE: 0", 54, Color.white, TextAnchor.MiddleRight);
            UIFactory.Place(scoreText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-235, 0), new Vector2(440, 100));

            // Coin panel
            var coinPanel = ui.Panel(rect, "CoinPanel", PanelDark);
            UIFactory.Place(coinPanel.rectTransform, new Vector2(1f, 1f), new Vector2(-170, -335), new Vector2(320, 100));
            coinText = ui.Text(coinPanel.rectTransform, "Coins", "0", 54, Color.white, TextAnchor.MiddleRight);
            UIFactory.Place(coinText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-150, 0), new Vector2(200, 90));
            var coinIcon = ui.Image(coinPanel.rectTransform, "Coin", DesertPalette.UiGold, ui.circle);
            UIFactory.Place(coinIcon.rectTransform, new Vector2(1f, 0.5f), new Vector2(-38, 0), new Vector2(62, 62));
            var coinShine = ui.Image(coinIcon.rectTransform, "Shine", new Color(1f, 0.95f, 0.6f, 0.9f), ui.circle);
            UIFactory.Place(coinShine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-8, 8), new Vector2(26, 26));

            // Distance under the coins
            distanceText = ui.Text(rect, "Distance", "0 m", 40, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleRight);
            UIFactory.Place(distanceText.rectTransform, new Vector2(1f, 1f), new Vector2(-180, -420), new Vector2(320, 56));

            // Combo banner (orange gradient)
            comboBanner = UIFactory.Rect("ComboBanner", rect);
            UIFactory.Place(comboBanner, new Vector2(1f, 1f), new Vector2(-210, -510), new Vector2(400, 96));
            comboGroup = comboBanner.gameObject.AddComponent<CanvasGroup>();
            comboGroup.blocksRaycasts = false;
            var grad = ui.RawImage(comboBanner, "Gradient");
            UIFactory.Stretch(grad.rectTransform);
            grad.texture = ctx.textures.HorizontalGradient("combo", DesertPalette.Hex(0xF27405, 0), DesertPalette.Hex(0xF27405, 235));
            comboText = ui.Text(comboBanner, "Label", "COMBO x2", 58, Color.white, TextAnchor.MiddleRight);
            UIFactory.Place(comboText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-195, 0), new Vector2(380, 90));
            comboBanner.gameObject.SetActive(false);

            // Boost / speed gauge, right side
            var gaugeBg = ui.Panel(rect, "BoostBg", BarBack);
            UIFactory.Place(gaugeBg.rectTransform, new Vector2(1f, 0.5f), new Vector2(-60, -40), new Vector2(46, 420));
            var gFill = UIFactory.Rect("BoostFill", gaugeBg.rectTransform);
            gFill.anchorMin = Vector2.zero; gFill.anchorMax = Vector2.one;
            gFill.offsetMin = new Vector2(6, 6); gFill.offsetMax = new Vector2(-6, -6);
            boostFill = gFill.gameObject.AddComponent<Image>();
            boostFill.sprite = ui.white; boostFill.type = Image.Type.Filled;
            boostFill.fillMethod = Image.FillMethod.Vertical; boostFill.fillAmount = 0f;
            boostFill.color = BarOrange; boostFill.raycastTarget = false;
            boostGlow = ui.Image(gaugeBg.rectTransform, "Glow", new Color(1f, 0.55f, 0.1f, 0f), ui.circle);
            UIFactory.Place(boostGlow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(110, 110));
            boostText = ui.Text(rect, "BoostLabel", "BOOST", 34, Color.white, TextAnchor.MiddleRight);
            UIFactory.Place(boostText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-195, 120), new Vector2(200, 50));
            speedText = ui.Text(rect, "Speed", "0 KM/H", 40, Color.white, TextAnchor.MiddleRight);
            UIFactory.Place(speedText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-195, -230), new Vector2(240, 56));

            // Centre: flip popup, GO!, hint
            var comboRt = UIFactory.Rect("ComboPopup", rect);
            Combo = comboRt.gameObject.AddComponent<ComboPopup>();
            Combo.Build(ui);

            go = ui.Text(rect, "Go", "GO!", 160, DesertPalette.UiGold);
            UIFactory.Place(go.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(600, 200));
            go.gameObject.SetActive(false);

            hint = ui.Text(rect, "Hint", HintText, 40, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 360), new Vector2(1000, 80));
            hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
            hintGroup.blocksRaycasts = false;
            hint.gameObject.SetActive(false);
        }

        public void OnRunStarted(bool showHint)
        {
            lastScore = lastCoins = lastDist = lastSpeed = lastPct = -1; lastChain = 0;
            bestDistance = Mathf.Max(0f, ctx.save.Data.bestDistance);
            Combo.Hide();
            comboBanner.gameObject.SetActive(false); comboTimer = 0f;
            go.gameObject.SetActive(false); goTimer = 0f;
            hintTimer = showHint ? 5f : 0f;
            hint.gameObject.SetActive(showHint);
            hintGroup.alpha = 1f;
            progressFill.fillAmount = 0f;
            progressText.text = bestDistance > 0f ? "0%" : "SET A BEST!";
        }

        public void ShowGo() { goTimer = 0.8f; go.gameObject.SetActive(true); }

        /// <summary>Called from GameController.LateUpdate. Text updates are throttled to 10 Hz and only on change.</summary>
        public void Refresh(int scoreValue, int distanceValue, int coinValue, float speedMps, float boost01, int chain, float udt)
        {
            if (!IsVisible) return;

            // continuous visuals (no allocation)
            float p = bestDistance > 0f ? Mathf.Clamp01(distanceValue / bestDistance) : 0f;
            progressFill.fillAmount = p;
            var mr = progressMarker; mr.anchoredPosition = new Vector2(6 + p * 548f, 0f);
            boostFill.fillAmount = Mathf.Lerp(boostFill.fillAmount, Mathf.Clamp01(boost01), Mathf.Min(1f, udt * 8f));
            boostFill.color = Color.Lerp(BarOrange, BarHot, boostFill.fillAmount);
            var gc = boostGlow.color; gc.a = boostFill.fillAmount * 0.6f; boostGlow.color = gc;
            boostGlow.rectTransform.anchoredPosition = new Vector2(0f, -408f * (1f - boostFill.fillAmount) - 6f);

            if (chain >= 2 && chain != lastChain)
            {
                comboText.text = ComboLabels[Mathf.Min(chain, ComboLabels.Length - 1)];
                comboBanner.gameObject.SetActive(true);
                comboGroup.alpha = 1f;
                comboTimer = 5f;
                ctx.uiRoot.Anim.Scale(comboBanner, 1.25f, 1f, 0.2f);
            }
            lastChain = chain;

            sinceText += udt;
            if (sinceText < 0.1f) return;
            bool changed = false;
            if (scoreValue != lastScore) { lastScore = scoreValue; scoreText.text = "SCORE: " + scoreValue.ToString("N0"); changed = true; }
            if (coinValue != lastCoins) { lastCoins = coinValue; coinText.text = coinValue.ToString(); changed = true; }
            if (distanceValue != lastDist) { lastDist = distanceValue; distanceText.text = distanceValue + " m"; changed = true; }
            int kmh = Mathf.RoundToInt(speedMps * 3.6f);
            if (kmh != lastSpeed) { lastSpeed = kmh; speedText.text = kmh + " KM/H"; changed = true; }
            if (bestDistance > 0f)
            {
                int pct = Mathf.FloorToInt(distanceValue / bestDistance * 100f);
                if (pct != lastPct)
                {
                    lastPct = pct;
                    progressText.text = pct >= 100 ? "NEW BEST!" : pct + "%";
                    changed = true;
                }
            }
            if (changed) sinceText = 0f;
        }

        public override void Tick(float udt)
        {
            Combo.Tick(udt);
            if (goTimer > 0f)
            {
                goTimer -= udt;
                if (goTimer <= 0f) go.gameObject.SetActive(false);
            }
            if (hintTimer > 0f)
            {
                hintTimer -= udt;
                hintGroup.alpha = Mathf.Clamp01(hintTimer / 0.6f);
                if (hintTimer <= 0f) hint.gameObject.SetActive(false);
            }
            if (comboTimer > 0f)
            {
                comboTimer -= udt;
                comboGroup.alpha = Mathf.Clamp01(comboTimer / 0.5f);
                if (comboTimer <= 0f) comboBanner.gameObject.SetActive(false);
            }
        }

        public override bool OnBack() { ctx.controller.PauseRun(); return true; }
    }
}
