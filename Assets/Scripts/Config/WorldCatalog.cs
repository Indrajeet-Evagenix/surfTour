using System;
using UnityEngine;

namespace SurfTour.Config
{
    public sealed class WorldDefinition
    {
        public readonly string id, displayName, tagline, previewKey;
        public readonly bool isPlayable;
        public readonly Color32 top, bottom, accent;

        public WorldDefinition(string id, string displayName, string tagline, bool isPlayable, Color32 top, Color32 bottom, Color32 accent)
        {
            this.id = id; this.displayName = displayName; this.tagline = tagline; previewKey = id;
            this.isPlayable = isPlayable; this.top = top; this.bottom = bottom; this.accent = accent;
        }
    }

    /// <summary>Static, immutable world list (design 16).</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class WorldCatalog
    {
        public const string SandId = "sand";

        static readonly WorldDefinition[] Worlds =
        {
            new WorldDefinition("sand", "Sand Dune Surfing", "Ride the golden dunes of the lost kingdom", true,
                DesertPalette.Hex(0xFFC86B), DesertPalette.Hex(0xE07A2E), DesertPalette.Hex(0xF2C230)),
            new WorldDefinition("lava", "Lava Boarding", "Outrun the eruption on an obsidian track", false,
                DesertPalette.Hex(0xFF6A00), DesertPalette.Hex(0x1A0A05), DesertPalette.Hex(0xFFB000)),
            new WorldDefinition("jungle", "Jungle River Rapids", "Shoot the rapids, dodge the crocs", false,
                DesertPalette.Hex(0x7BC950), DesertPalette.Hex(0x3B2A14), DesertPalette.Hex(0xA8E063)),
            new WorldDefinition("neon", "Neon Sky-Rails", "Grind the rails above a synthwave city", false,
                DesertPalette.Hex(0x2B0F4C), DesertPalette.Hex(0x0A0518), DesertPalette.Hex(0x00F0FF)),
        };

        public static int Count => Worlds.Length;
        public static WorldDefinition Get(int index) => Worlds[index];

        public static bool TryGet(string id, out WorldDefinition def)
        {
            for (int i = 0; i < Worlds.Length; i++)
            {
                if (string.Equals(id, Worlds[i].id, StringComparison.Ordinal)) { def = Worlds[i]; return true; }
            }
            def = null;
            return false;
        }

        public static bool CanStart(string id) => !string.IsNullOrEmpty(id) && TryGet(id, out var d) && d.isPlayable;
    }
}
