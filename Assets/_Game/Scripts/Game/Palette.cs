using System.Collections.Generic;
using UnityEngine;

namespace ArrowOut.Game
{
    public static class Palette
    {
        public static readonly Color Background = Hex(0xF3EFE6);
        public static readonly Color Panel = Hex(0xFFFFFF);
        public static readonly Color PanelShadow = Hex(0xDDD6C6);
        public static readonly Color Muted = Hex(0x9A9689);
        public static readonly Color Dot = Hex(0xD9D3C5);
        public static readonly Color Ink = Hex(0x2B2D42);
        public static readonly Color Heart = Hex(0xE5484D);
        public static readonly Color HeartLost = Hex(0xD9D3C5);
        public static readonly Color Warning = Hex(0xD7263D);
        public static readonly Color Button = Hex(0x2F6FED);
        public static readonly Color Won = Hex(0x2FA36B);
        public static readonly Color Obstacle = Hex(0x5B6478);
        public static readonly Color ObstacleLight = Hex(0xAEB6C6);
        public static readonly Color Rope = Hex(0xFFFFFF);
        public static readonly Color Hint = Hex(0xFFC21A);

        // Tên màu dùng trong trường "color" của file màn.
        static readonly Dictionary<string, Color> Arrows = new Dictionary<string, Color>
        {
            { "blue", Hex(0x2F6FED) },
            { "red", Hex(0xE5484D) },
            { "green", Hex(0x2FA36B) },
            { "orange", Hex(0xF08A24) },
            { "purple", Hex(0x8B5CF6) },
            { "yellow", Hex(0xE0B010) },
            { "pink", Hex(0xE8589C) },
            { "teal", Hex(0x17A2B8) }
        };

        public static readonly IReadOnlyList<Color> ArrowColors = new List<Color>(Arrows.Values);

        public static bool HasArrowColor(string name) => name != null && Arrows.ContainsKey(name);

        public static Color ArrowColor(string name) => HasArrowColor(name) ? Arrows[name] : Ink;

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
