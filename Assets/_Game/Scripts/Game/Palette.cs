using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Board colors. UI colors live in the prefabs, arrow colors in GameConfig.</summary>
    static class Palette
    {
        public static readonly Color Background = Hex(0xBFE6FA);
        public static readonly Color Panel = Hex(0xFFFFFF);
        public static readonly Color PanelShadow = Hex(0xA9CBE0);
        public static readonly Color Dot = Hex(0xC6D9E6);
        public static readonly Color Ink = Hex(0x2B2D42);
        public static readonly Color Warning = Hex(0xD7263D);
        public static readonly Color Hint = Hex(0xFFE58A); // light yellow shine that runs along a hinted arrow

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
