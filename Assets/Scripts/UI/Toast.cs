using SurfTour.Config;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>Pill message at the top of the safe area: fade in 0.15 s, hold 1.8 s, fade out 0.3 s (design 15.2).</summary>
    public sealed class Toast : MonoBehaviour
    {
        CanvasGroup group;
        Text text;
        float t = -1f;

        public void Build(UIFactory ui)
        {
            var rt = (RectTransform)transform;
            UIFactory.Place(rt, new Vector2(0.5f, 1f), new Vector2(0, -260), new Vector2(900, 120));
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            var bg = ui.Panel(rt, "Bg", DesertPalette.UiPanel);
            UIFactory.Stretch(bg.rectTransform);
            text = ui.Text(rt, "Text", "", 40, Color.white);
            UIFactory.Stretch(text.rectTransform);
            group.alpha = 0f;
            gameObject.SetActive(false);
        }

        public void Show(string message)
        {
            text.text = message;
            t = 0f;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Tick(float udt)
        {
            if (t < 0f) return;
            t += udt;
            if (t < 0.15f) group.alpha = t / 0.15f;
            else if (t < 1.95f) group.alpha = 1f;
            else if (t < 2.25f) group.alpha = 1f - (t - 1.95f) / 0.3f;
            else { group.alpha = 0f; t = -1f; gameObject.SetActive(false); }
        }
    }
}
