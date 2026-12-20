using SurfTour.Config;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>Two-line landing text with a scale pop and fade (design 9).</summary>
    public sealed class ComboPopup : MonoBehaviour
    {
        Text line1, line2;
        CanvasGroup group;
        float t = -1f;

        public void Build(UIFactory ui)
        {
            var rt = (RectTransform)transform;
            UIFactory.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0, 420), new Vector2(900, 240));
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            line1 = ui.Text(rt, "Line1", "", 96, DesertPalette.UiGold);
            UIFactory.Place(line1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(900, 120));
            line2 = ui.Text(rt, "Line2", "", 56, Color.white);
            UIFactory.Place(line2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(900, 80));
            gameObject.SetActive(false);
        }

        public void Show(string a, string b)
        {
            line1.text = a; line2.text = b;
            t = 0f;
            gameObject.SetActive(true);
        }

        public void Hide() { t = -1f; gameObject.SetActive(false); }

        public void Tick(float udt)
        {
            if (t < 0f) return;
            t += udt;
            float s;
            if (t < 0.12f) s = Mathf.Lerp(0.6f, 1.15f, t / 0.12f);
            else if (t < 0.25f) s = Mathf.Lerp(1.15f, 1f, (t - 0.12f) / 0.13f);
            else s = 1f;
            transform.localScale = new Vector3(s, s, 1f);
            group.alpha = t < 0.9f ? 1f : Mathf.Clamp01(1f - (t - 0.9f) / 0.3f);
            if (t > 1.2f) Hide();
        }
    }
}
