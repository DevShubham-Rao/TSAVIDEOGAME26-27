using UnityEngine;

namespace SignalLost
{
    /// <summary>Sorting colors. Prism counts as any color; Gold matches no chute.</summary>
    public enum BlobColor { Red = 0, Blue = 1, Green = 2, Gold = 3, Prism = 4 }

    public enum BlobState { Inactive, Drifting, Held, Flying, Compressed, Arranged, Escaping, Absorbing, Popping }

    /// <summary>What caused a blob to pop. No combat: blobs are popped, collected or compressed.</summary>
    public enum PopCause { Click, Crit, Chain, Shockwave, Drone, Event }

    public enum GameState { Loading, MainMenu, Playing, Finale, Ending }

    public static class Palette
    {
        // Art direction: a matte, hard-working station in deep space, lit by glowing Static.
        // The interface is painted metal: solid plates, quiet lines, yellow for the station, Data and the main button.
        public static readonly Color Ink = Hex("#0A1022");
        public static readonly Color Panel = Hex("#141C33");
        public static readonly Color Raised = Hex("#1E2947");
        public static readonly Color Well = Hex("#0C1328");
        public static readonly Color Line = Hex("#3A4A75");
        public static readonly Color Paper = Hex("#F2EFE4");
        public static readonly Color Text = Hex("#E8ECF5");
        public static readonly Color TextSoft = Hex("#A9B6D3");
        public static readonly Color Dim = Hex("#7C89A8");
        public static readonly Color Accent = Hex("#FFC42E");
        public static readonly Color Good = Hex("#6FE08A");
        public static readonly Color Bad = Hex("#FF6A5E");
        public static readonly Color Echo = Hex("#B9A2FF");
        /// <summary>Upgrade tiers 1 to 6, from plain steel to gold.</summary>
        private static readonly Color[] tiers = { Hex("#93A4C3"), Hex("#58C9A3"), Hex("#5E9BFF"), Hex("#D27BFF"), Hex("#FF8F45"), Hex("#FFC42E") };
        public static Color Tier(int t) { return tiers[Mathf.Clamp(t, 1, tiers.Length) - 1]; }

        // The world: moon rock and painted hull.
        public static readonly Color Moon = Hex("#3A3F55");
        public static readonly Color Station = Hex("#E3E4E2");

        // Cyan is the signal: Antennas, Signal Cores, the way to win. The neon colors below belong to the Static.
        public static readonly Color Cyan = Hex("#3BF0FF");
        public static readonly Color Red = Hex("#FF3B6B");
        public static readonly Color Blue = Hex("#3BC8FF");
        public static readonly Color Green = Hex("#7CFF3B");
        public static readonly Color Gold = Accent;
        public static readonly Color Magenta = Hex("#FF4BE1");
        public static readonly Color Orange = Hex("#FF8A3B");
        public static readonly Color Pink = Hex("#FF8AD8");
        public static readonly Color Purple = Hex("#8E5BFF");

        public static Color Hex(string hex)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            return Color.white;
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Color ForBlob(BlobColor c)
        {
            switch (c)
            {
                case BlobColor.Red: return Red;
                case BlobColor.Blue: return Blue;
                case BlobColor.Green: return Green;
                case BlobColor.Gold: return Gold;
                default: return Color.white;
            }
        }

        public static BlobColor ParseColor(string s)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "blue": return BlobColor.Blue;
                case "green": return BlobColor.Green;
                case "gold": return BlobColor.Gold;
                case "prism": return BlobColor.Prism;
                default: return BlobColor.Red;
            }
        }

        /// <summary>Cycling rainbow used by Prism blobs and confetti.</summary>
        public static Color Rainbow(float t)
        {
            return Color.HSVToRGB(Mathf.Repeat(t, 1f), 0.75f, 1f);
        }
    }
}
