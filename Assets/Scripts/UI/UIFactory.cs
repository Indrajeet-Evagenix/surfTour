using SurfTour.Config;
using SurfTour.Core;
using SurfTour.Gameplay.Visuals;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>A built button with its parts.</summary>
    public sealed class UIButton
    {
        public Button button;
        public Image image;
        public Text label;
        public RectTransform rect;

        public bool Interactable { get => button.interactable; set => button.interactable = value; }
        public void SetActive(bool on) { if (rect.gameObject.activeSelf != on) rect.gameObject.SetActive(on); }
        public void SetLabel(string s) { if (label.text != s) label.text = s; }
    }

    /// <summary>Press-scale feedback for buttons (no Update).</summary>
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public void OnPointerDown(PointerEventData e) { transform.localScale = new Vector3(0.95f, 0.95f, 1f); }
        public void OnPointerUp(PointerEventData e) { transform.localScale = Vector3.one; }
        public void OnPointerExit(PointerEventData e) { transform.localScale = Vector3.one; }
        void OnDisable() { transform.localScale = Vector3.one; }
    }

    /// <summary>Widget builders with the cached font and rounded sprite (design 15.1). Instance, no static state.</summary>
    public sealed class UIFactory
    {
        public readonly Font font;
        public readonly Sprite rounded;
        public readonly Sprite circle;
        public readonly Sprite white;
        readonly AudioManager audio;

        public UIFactory(ProceduralTextures tex, AudioManager audio)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) GameLog.Error("Built-in font LegacyRuntime.ttf missing");
            rounded = tex.RoundedRect();
            circle = tex.Circle();
            white = tex.White();
            this.audio = audio;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>Anchor at a normalized point of the parent, offset in reference pixels.</summary>
        public static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        public Image Image(Transform parent, string name, Color color, Sprite sprite = null, bool sliced = false)
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : white;
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public Image Panel(Transform parent, string name, Color color) => Image(parent, name, color, rounded, true);

        public RawImage RawImage(Transform parent, string name)
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            return img;
        }

        public Text Text(Transform parent, string name, string s, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, bool outline = true)
        {
            var r = Rect(name, parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = color; t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline)
            {
                var o = r.gameObject.AddComponent<Outline>();
                o.effectColor = DesertPalette.UiOutline;
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        public UIButton Button(Transform parent, string name, string label, Vector2 size, Color color, UnityAction onClick, int fontSize = 56)
        {
            var b = new UIButton();
            b.image = Panel(parent, name, color);
            b.image.raycastTarget = true;
            b.rect = b.image.rectTransform;
            b.rect.sizeDelta = size;
            b.button = b.rect.gameObject.AddComponent<Button>();
            b.button.targetGraphic = b.image;
            var colors = b.button.colors;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            b.button.colors = colors;
            b.rect.gameObject.AddComponent<PressScale>();
            var a = audio;
            b.button.onClick.AddListener(() => { if (a != null) a.Play(Sfx.Button); onClick?.Invoke(); });
            b.label = Text(b.rect, "Label", label, fontSize, Color.white);
            Stretch(b.label.rectTransform);
            return b;
        }

        /// <summary>Coin pill: gold circle icon plus balance text.</summary>
        public Text CoinPill(Transform parent, Vector2 anchor, Vector2 pos)
        {
            var bg = Panel(parent, "CoinPill", DesertPalette.UiPanel);
            Place(bg.rectTransform, anchor, pos, new Vector2(300, 100));
            var icon = Image(bg.rectTransform, "Scarab", DesertPalette.UiGold, circle);
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(55, 0), new Vector2(64, 64));
            var t = Text(bg.rectTransform, "Balance", "0", 50, Color.white, TextAnchor.MiddleRight);
            Place(t.rectTransform, new Vector2(1f, 0.5f), new Vector2(-110, 0), new Vector2(180, 90));
            return t;
        }
    }
}
