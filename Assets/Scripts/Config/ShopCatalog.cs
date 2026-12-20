using System;
using UnityEngine;

namespace SurfTour.Config
{
    public enum ShopCategory { Rider, Board }

    public sealed class RiderDef
    {
        public readonly string id, name; public readonly int price;
        public readonly Color32 outfit, pants, scarf, lens, skin, trim;
        public RiderDef(string id, string name, int price, uint outfit, uint scarf, uint trim, uint pants = 0x6B4E31, uint lens = 0xF2A93B, uint skin = 0xE0A878)
        {
            this.id = id; this.name = name; this.price = price;
            this.outfit = DesertPalette.Hex(outfit); this.scarf = DesertPalette.Hex(scarf); this.trim = DesertPalette.Hex(trim);
            this.pants = DesertPalette.Hex(pants); this.lens = DesertPalette.Hex(lens); this.skin = DesertPalette.Hex(skin);
        }
    }

    public sealed class BoardDef
    {
        public readonly string id, name; public readonly int price;
        public readonly Color32 deck, stripe; public readonly float length, width;
        public BoardDef(string id, string name, int price, uint deck, uint stripe, float length, float width)
        {
            this.id = id; this.name = name; this.price = price;
            this.deck = DesertPalette.Hex(deck); this.stripe = DesertPalette.Hex(stripe); this.length = length; this.width = width;
        }
    }

    /// <summary>Code-defined shop items with stable IDs (design 14.1).</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ShopCatalog
    {
        public const string DefaultRider = "explorer";
        public const string DefaultBoard = "plank";

        static readonly RiderDef[] Riders =
        {
            new RiderDef("explorer", "Desert Explorer", 0,    0xC8A165, 0xD64545, 0x8A6A3A),
            new RiderDef("nomad",    "Dune Nomad",      500,  0x3B4A8C, 0xF2B705, 0x2A3566, 0x2E2A40),
            new RiderDef("raider",   "Ruin Raider",     1000, 0x6B7F3A, 0xF27405, 0x4C5C28, 0x4A3A22),
            new RiderDef("sunset",   "Sunset Rider",    1500, 0xF2786D, 0x7A3EB1, 0xC9564C, 0x5A3A5A, 0x7FD0F0),
            new RiderDef("oasis",    "Oasis Scout",     2500, 0x1FA39A, 0xFFFFFF, 0x167870, 0x3A4A4A),
            new RiderDef("pharaoh",  "Golden Pharaoh",  5000, 0xF5E6C8, 0x2456B5, 0xE0B030, 0xE0B030, 0x2456B5, 0xC88E5E),
        };

        static readonly BoardDef[] Boards =
        {
            new BoardDef("plank",    "Driftwood Plank", 0,    0x9C6B3C, 0x7A5230, 1.9f, 0.5f),
            new BoardDef("scarab",   "Scarab Deck",     400,  0x23B5B5, 0xF2C230, 1.9f, 0.5f),
            new BoardDef("dune",     "Dune Racer",      800,  0xD93B3B, 0xFFFFFF, 2.0f, 0.45f),
            new BoardDef("lotus",    "Lotus Board",     1500, 0xF7A1C4, 0xFFFFFF, 1.8f, 0.55f),
            new BoardDef("sun",      "Sun Disc",        3000, 0xF2C230, 0xF27405, 1.9f, 0.55f),
            new BoardDef("obsidian", "Obsidian Edge",   5000, 0x1E1E24, 0xFF6A00, 2.05f, 0.48f),
        };

        public static int RiderCount => Riders.Length;
        public static int BoardCount => Boards.Length;
        public static RiderDef RiderAt(int i) => Riders[i];
        public static BoardDef BoardAt(int i) => Boards[i];
        public static int Count(ShopCategory c) => c == ShopCategory.Rider ? Riders.Length : Boards.Length;

        public static RiderDef FindRider(string id)
        {
            for (int i = 0; i < Riders.Length; i++) if (string.Equals(Riders[i].id, id, StringComparison.Ordinal)) return Riders[i];
            return null;
        }

        public static BoardDef FindBoard(string id)
        {
            for (int i = 0; i < Boards.Length; i++) if (string.Equals(Boards[i].id, id, StringComparison.Ordinal)) return Boards[i];
            return null;
        }

        public static bool Exists(ShopCategory c, string id) => c == ShopCategory.Rider ? FindRider(id) != null : FindBoard(id) != null;

        public static bool TryGetPrice(ShopCategory c, string id, out int price)
        {
            if (c == ShopCategory.Rider) { var r = FindRider(id); price = r != null ? r.price : 0; return r != null; }
            var b = FindBoard(id); price = b != null ? b.price : 0; return b != null;
        }

        public static string IdAt(ShopCategory c, int i) => c == ShopCategory.Rider ? Riders[i].id : Boards[i].id;
        public static string NameAt(ShopCategory c, int i) => c == ShopCategory.Rider ? Riders[i].name : Boards[i].name;
        public static int PriceAt(ShopCategory c, int i) => c == ShopCategory.Rider ? Riders[i].price : Boards[i].price;
        public static string DefaultId(ShopCategory c) => c == ShopCategory.Rider ? DefaultRider : DefaultBoard;
    }
}
