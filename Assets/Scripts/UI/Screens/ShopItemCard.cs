using System;
using SurfTour.Config;
using UnityEngine;
using UnityEngine.UI;

namespace SurfTour.UI
{
    /// <summary>One grid cell in the shop: swatches, name and state label (design 15.2).</summary>
    public sealed class ShopItemCard : MonoBehaviour
    {
        Image bg;
        readonly Image[] swatches = new Image[3];
        Text nameText, stateText;
        public int Index { get; private set; }

        public void Build(UIFactory ui, int index, Action<int> onTap)
        {
            Index = index;
            var rt = (RectTransform)transform;
            bg = gameObject.AddComponent<Image>();
            bg.sprite = ui.rounded; bg.type = Image.Type.Sliced; bg.color = DesertPalette.UiPanel;
            var btn = gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => onTap(Index));
            gameObject.AddComponent<PressScale>();
            for (int i = 0; i < 3; i++)
            {
                swatches[i] = ui.Panel(rt, "Swatch" + i, Color.white);
                UIFactory.Place(swatches[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(-90 + i * 90, -55), new Vector2(76, 60));
            }
            nameText = ui.Text(rt, "Name", "", 40, Color.white);
            UIFactory.Place(nameText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -5), new Vector2(440, 60));
            stateText = ui.Text(rt, "State", "", 36, DesertPalette.UiGold);
            UIFactory.Place(stateText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(440, 56));
        }

        public void Set(string itemName, Color32 a, Color32 b, Color32 c, string state, Color stateColor, bool selected)
        {
            nameText.text = itemName;
            swatches[0].color = a; swatches[1].color = b; swatches[2].color = c;
            stateText.text = state; stateText.color = stateColor;
            bg.color = selected ? (Color)DesertPalette.UiSecondary : (Color)DesertPalette.UiPanel;
        }
    }
}
