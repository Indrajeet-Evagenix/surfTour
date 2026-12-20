using System;
using SurfTour.Config;
using SurfTour.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.Ads
{
    /// <summary>Editor and no-SDK ad service with a full-screen fake overlay (design 12.2).</summary>
    public sealed class MockAdService : MonoBehaviour, IAdService
    {
        AdTuning t;
        TimeController time;

        GameObject overlay;
        Text bodyText;
        Image progressFill;
        Button closeButton;

        bool showing, rewardedMode;
        float remaining, duration;
        int lastShownSecond = -1;
        Action onReward; Action<string> onFail; Action<bool> onClosed;

        float readySampleTime = -10f;
        bool readySample = true;

        static readonly string[] CountdownText =
        {
            "Sponsored placeholder - reward in 0", "Sponsored placeholder - reward in 1", "Sponsored placeholder - reward in 2",
            "Sponsored placeholder - reward in 3", "Sponsored placeholder - reward in 4", "Sponsored placeholder - reward in 5",
            "Sponsored placeholder - reward in 6", "Sponsored placeholder - reward in 7", "Sponsored placeholder - reward in 8",
            "Sponsored placeholder - reward in 9",
        };

        public void Configure(AdTuning tuning, TimeController timeController) { t = tuning; time = timeController; }

        public void Initialize() { GameLog.Info("Mock ad service active"); }

        public bool IsShowing => showing;
        public bool IsLoadingRewarded => false;
        public bool IsRewardedReady => !showing && SampleReady();
        public bool IsInterstitialReady => !showing && SampleReady();

        bool SampleReady()
        {
            float now = Time.realtimeSinceStartup;
            if (now - readySampleTime >= 1f)
            {
                readySampleTime = now;
                float chance = t != null ? t.mockNotReadyChance : 0f;
                readySample = chance <= 0f || UnityEngine.Random.value >= chance;
            }
            return readySample;
        }

        public void ShowRewarded(Action reward, Action<string> fail)
        {
            if (showing) { fail?.Invoke("busy"); return; }
            if (!IsRewardedReady) { fail?.Invoke("not_ready"); return; }
            onReward = reward; onFail = fail; onClosed = null;
            Open(true, t != null ? t.mockRewardedSeconds : 3f);
        }

        public void ShowInterstitial(Action<bool> closed)
        {
            if (showing || !IsInterstitialReady) { closed?.Invoke(false); return; }
            onClosed = closed; onReward = null; onFail = null;
            Open(false, t != null ? t.mockInterstitialSeconds : 2f);
        }

        void Open(bool rewarded, float seconds)
        {
            EnsureOverlay();
            rewardedMode = rewarded;
            duration = Mathf.Max(0.1f, seconds);
            remaining = duration;
            lastShownSecond = -1;
            showing = true;
            time?.PushAdPause();
            overlay.SetActive(true);
            UpdateText();
        }

        void Update()
        {
            if (!showing) return;
            remaining -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            UpdateText();
            if (remaining <= 0f) Finish(true);
        }

        void UpdateText()
        {
            int sec = Mathf.Clamp(Mathf.CeilToInt(remaining), 0, CountdownText.Length - 1);
            if (sec != lastShownSecond)
            {
                lastShownSecond = sec;
                bodyText.text = rewardedMode ? CountdownText[sec] : "Sponsored placeholder";
            }
            progressFill.fillAmount = 1f - Mathf.Clamp01(remaining / duration);
        }

        void OnClosePressed() { if (showing) Finish(false); }

        void Finish(bool completed)
        {
            showing = false;
            overlay.SetActive(false);
            time?.PopAdPause();
            var r = onReward; var f = onFail; var c = onClosed;
            onReward = null; onFail = null; onClosed = null;
            if (rewardedMode)
            {
                if (completed) r?.Invoke(); else f?.Invoke("closed");
            }
            else c?.Invoke(true);
        }

        void EnsureOverlay()
        {
            if (overlay != null) return;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            overlay = new GameObject("MockAdCanvas");
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = overlay.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            overlay.AddComponent<GraphicRaycaster>();

            var bg = NewRect("Bg", overlay.transform);
            Stretch(bg);
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.color = new Color(0f, 0f, 0f, 0.92f);
            bgImg.raycastTarget = true;

            var title = MakeText("Title", overlay.transform, font, "TEST AD", 110, new Color(1f, 0.85f, 0.3f));
            title.rectTransform.anchoredPosition = new Vector2(0, 260);
            bodyText = MakeText("Body", overlay.transform, font, "", 44, Color.white);
            bodyText.rectTransform.anchoredPosition = new Vector2(0, 100);

            var barBg = NewRect("BarBg", overlay.transform);
            barBg.sizeDelta = new Vector2(700, 36);
            barBg.anchoredPosition = new Vector2(0, -20);
            var barBgImg = barBg.gameObject.AddComponent<Image>();
            barBgImg.color = new Color(1f, 1f, 1f, 0.2f);
            barBgImg.raycastTarget = false;

            var fill = NewRect("Fill", barBg);
            Stretch(fill);
            progressFill = fill.gameObject.AddComponent<Image>();
            progressFill.color = new Color(0.95f, 0.45f, 0.02f);
            progressFill.raycastTarget = false;
            var tex = Texture2D.whiteTexture;
            progressFill.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;

            var btnRect = NewRect("Close", overlay.transform);
            btnRect.sizeDelta = new Vector2(520, 130);
            btnRect.anchoredPosition = new Vector2(0, -260);
            var btnImg = btnRect.gameObject.AddComponent<Image>();
            btnImg.color = new Color(0.25f, 0.25f, 0.25f, 1f);
            closeButton = btnRect.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = btnImg;
            closeButton.onClick.AddListener(OnClosePressed);
            var lbl = MakeText("Label", btnRect, font, "Close (no reward)", 44, Color.white);
            Stretch(lbl.rectTransform);

            overlay.SetActive(false);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        static Text MakeText(string name, Transform parent, Font font, string s, int size, Color c)
        {
            var r = NewRect(name, parent);
            r.sizeDelta = new Vector2(1000, size * 1.6f);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
