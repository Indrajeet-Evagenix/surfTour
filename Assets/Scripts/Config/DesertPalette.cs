using UnityEngine;

namespace SurfTour.Config
{
    /// <summary>Colour constants for the Sand world (hex values from the design).</summary>
    public static class DesertPalette
    {
        public static Color32 Hex(uint rgb, byte a = 255) =>
            new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), a);

        public static readonly Color32 Sand = Hex(0xF2D29B);
        public static readonly Color32 SandBand = Hex(0xE9C68C);
        public static readonly Color32 Groove = Hex(0xE4BD80);
        public static readonly Color32 Sandstone = Hex(0xD9A066);
        public static readonly Color32 SandstoneSeam = Hex(0xB9814C);
        public static readonly Color32 Skirt = Hex(0xE3B676);
        public static readonly Color32 Ground = Hex(0xEDC98E);
        public static readonly Color32 Fog = Hex(0xF1DAB2);
        public static readonly Color32 SkyZenith = Hex(0x7DB9E6);
        public static readonly Color32 SkyMid = Hex(0xD3E4EA);
        public static readonly Color32 SkyHorizon = Hex(0xF1DAB2);
        public static readonly Color32 Sun = Hex(0xFFF4C0);
        public static readonly Color32 LightColor = Hex(0xFFE9C4);
        public static readonly Color32 Ambient = Hex(0x9C8A78);
        public static readonly Color32 Spray = Hex(0xF0D7A0);

        public static readonly Color32 CactusGreen = Hex(0x5E8C3A);
        public static readonly Color32 CactusDark = Hex(0x4A7230);
        public static readonly Color32 Stone = Hex(0xC9A878);
        public static readonly Color32 StoneDark = Hex(0x9C7B52);
        public static readonly Color32 Hieroglyph = Hex(0x3E6E8E);
        public static readonly Color32 Gold = Hex(0xF2C230);
        public static readonly Color32 GoldDark = Hex(0xB8860B);
        public static readonly Color32 RampSand = Hex(0xE8C185);
        public static readonly Color32 RampBig = Hex(0xE0A860);
        public static readonly Color32 PalmTrunk = Hex(0x8B6A40);
        public static readonly Color32 PalmLeaf = Hex(0x4E9A3C);
        public static readonly Color32 Dune = Hex(0xEBC287);
        public static readonly Color32 Pyramid = Hex(0xDDB57A);
        public static readonly Color32 Oasis = Hex(0x2FC4C0);

        // UI palette (design 15.1)
        public static readonly Color32 UiPrimary = Hex(0xF27405);
        public static readonly Color32 UiSecondary = Hex(0x2C7DA0);
        public static readonly Color32 UiPanel = Hex(0x3A2618, 217);
        public static readonly Color32 UiGold = Hex(0xF2C230);
        public static readonly Color32 UiOutline = Hex(0x2A1A0E);
        public static readonly Color32 UiRed = Hex(0xE04040);
        public static readonly Color32 ShopBg = Hex(0xF3E2C0);
    }
}
