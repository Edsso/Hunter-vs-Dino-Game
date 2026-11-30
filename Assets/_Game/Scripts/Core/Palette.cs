using UnityEngine;

namespace HunterVsDino.Core
{
    /// <summary>
    /// The game's fixed color palette (see docs/ART_BIBLE.md). New code reads colors from here
    /// instead of writing literal values, so the whole game keeps one coherent look.
    /// </summary>
    public static class Palette
    {
        // Scene palette
        public static readonly Color Ground = Hex(0x2A3A26);
        public static readonly Color GroundDetail = Hex(0x3A5232);
        public static readonly Color CharacterPrimary = Hex(0x8A9A5B);
        public static readonly Color CharacterSecondary = Hex(0xC9A66B);
        public static readonly Color Threat = Hex(0xC8642E);
        public static readonly Color Shadow = Hex(0x141C12);
        public static readonly Color AccentXP = Hex(0x4DD9FF);

        // System colors
        public static readonly Color DNA = Hex(0xF27AF2);
        public static readonly Color Damage = Hex(0xE8413A);
        public static readonly Color Gold = Hex(0xF2B134);
        public static readonly Color Text = Hex(0xF4ECD8);
        public static readonly Color Ally = Hex(0x5CFF73);

        /// <summary>Same color with a different alpha.</summary>
        public static Color WithAlpha(this Color c, float a) => new(c.r, c.g, c.b, a);

        private static Color Hex(int rgb) =>
            new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
