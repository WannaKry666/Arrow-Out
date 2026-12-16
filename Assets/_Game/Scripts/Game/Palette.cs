using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Màu của bảng chơi. Màu giao diện nằm trong prefab, màu mũi tên nằm trong GameConfig.</summary>
    static class Palette
    {
        public static readonly Color Background = Hex(0xF3EFE6);
        public static readonly Color Panel = Hex(0xFFFFFF);
        public static readonly Color PanelShadow = Hex(0xDDD6C6);
        public static readonly Color Dot = Hex(0xD9D3C5);
        public static readonly Color Ink = Hex(0x2B2D42);
        public static readonly Color Warning = Hex(0xD7263D);
        public static readonly Color Obstacle = Hex(0x5B6478);
        public static readonly Color ObstacleLight = Hex(0xAEB6C6);
        public static readonly Color Rope = Hex(0xFFFFFF);
        public static readonly Color Hint = Hex(0xFFC21A);

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
