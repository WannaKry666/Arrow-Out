using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Số liệu chung cho mọi màn, chỉnh trong Inspector ở Resources/GameConfig. Dữ liệu từng màn nằm trong file JSON.</summary>
    [CreateAssetMenu(menuName = "Arrow Out/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Serializable]
        public struct ArrowColor
        {
            [Tooltip("Tên dùng trong trường \"color\" của file màn")] public string name;
            public Color color;
        }

        [Header("Mũi tên")]
        [Tooltip("Tốc độ trườn ra, ô mỗi giây"), Min(1)] public float escapeSpeed = 16;
        [Tooltip("Tốc độ nhích khi bị chặn, ô mỗi giây"), Min(1)] public float bumpSpeed = 12;
        [Tooltip("Nhích thêm bao nhiêu vào ô bị chặn"), Range(0, 0.5f)] public float bumpReach = 0.3f;
        public List<ArrowColor> arrowColors = new List<ArrowColor>();

        [Header("Đồng hồ")]
        [Tooltip("Còn bao nhiêu giây thì đồng hồ đổi màu"), Min(0)] public float warningSeconds = 10;
        [Tooltip("Còn bao nhiêu giây thì kêu tích tắc"), Min(0)] public int tickSeconds = 5;

        [Header("Nhịp chơi")]
        [Tooltip("Gỡ liên tiếp trong khoảng này thì âm cao dần, giây"), Min(0)] public float comboSeconds = 1.2f;
        [Tooltip("Âm cao thêm tối đa bao nhiêu nửa cung"), Min(0)] public int maxCombo = 10;
        [Tooltip("Thời gian bảng hiện ra, giây"), Min(0.01f)] public float introSeconds = 0.35f;
        [Tooltip("Chờ bao lâu mới hiện bảng thua, giây"), Min(0)] public float losePause = 0.6f;

        static GameConfig current;

        public static GameConfig Current => current ? current : current = Resources.Load<GameConfig>("GameConfig");

        public bool HasArrowColor(string colorName) => arrowColors.Exists(c => c.name == colorName);

        public Color ColorOf(string colorName) =>
            HasArrowColor(colorName) ? arrowColors.Find(c => c.name == colorName).color : Palette.Ink;
    }
}
