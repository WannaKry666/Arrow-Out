using System;
using System.Collections.Generic;
using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Shared values for every level, edited in the Inspector on Resources/GameConfig. Per-level data lives in the JSON files.</summary>
    [CreateAssetMenu(menuName = "Arrow Out/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Serializable]
        public struct ArrowColor
        {
            [Tooltip("Tên dùng trong trường \"color\" của file màn")] public string name;
            [Tooltip("Màu của mũi tên")] public Color color;
        }

        [Header("Arrows")]
        [Tooltip("Tốc độ trườn ra, ô mỗi giây"), Min(1)] public float escapeSpeed = 16;
        [Tooltip("Tốc độ nhích khi bị chặn, ô mỗi giây"), Min(1)] public float bumpSpeed = 12;
        [Tooltip("Nhích thêm bao nhiêu vào ô bị chặn"), Range(0, 0.5f)] public float bumpReach = 0.3f;
        [Tooltip("Bảng màu mũi tên. Tên phải khớp trường \"color\" trong file màn")]
        public List<ArrowColor> arrowColors = new List<ArrowColor>();

        [Header("Board")]
        [Tooltip("Ô to nhất: bề ngang màn hình chứa ít nhất bao nhiêu ô. Bảng nhỏ không phóng to quá cỡ này"), Min(4)]
        public float minCellsAcross = 14;
        [Tooltip("Ô nhỏ nhất khi bảng còn vừa màn hình: bề ngang chứa nhiều nhất bao nhiêu ô. Bảng rộng hơn thế thì ô buộc phải nhỏ hơn cho vừa"), Min(4)]
        public float maxCellsAcross = 20;
        [Tooltip("Bảng muốn chiếm bao nhiêu phần bề ngang màn hình; cỡ ô co giãn trong khoảng trên để gần với tỉ lệ này"), Range(0.3f, 1f)]
        public float boardWidthShare = 0.8f;
        [Tooltip("Độ dày nét mũi tên, tính theo phần bề ngang màn hình (0.011 = 1,1%). Bảng to thì ô nhỏ nhưng nét vẫn dày như nhau trên màn hình"), Range(0.002f, 0.03f)]
        public float strokeScreenShare = 0.011f;

        [Header("Timer")]
        [Tooltip("Còn bao nhiêu giây thì đồng hồ đổi màu"), Min(0)] public float warningSeconds = 10;
        [Tooltip("Còn bao nhiêu giây thì kêu tích tắc"), Min(0)] public int tickSeconds = 5;
        [Tooltip("Mỗi lượt dừng giờ kéo dài bao nhiêu giây"), Min(0.1f)] public float freezeSeconds = 10;

        [Header("Boosters")]
        [Tooltip("Số Gợi ý người chơi mới có sẵn. Sau đó booster là kho riêng của người chơi, màn nào cũng dùng được"), Min(0)]
        public int startHints = 3;
        [Tooltip("Số Ngưng đọng người chơi mới có sẵn"), Min(0)] public int startFreezes = 3;
        [Tooltip("Gợi ý: độ dài vệt sáng chạy dọc mũi tên, tính bằng ô"), Range(0.2f, 3)] public float hintShineLength = 0.8f;
        [Tooltip("Gợi ý: tốc độ vệt sáng, ô mỗi giây"), Min(0.5f)] public float hintShineSpeed = 4;
        [Tooltip("Gợi ý: nghỉ bao lâu giữa hai lượt vệt sáng, giây"), Min(0)] public float hintShinePause = 0.6f;
        [Tooltip("Gợi ý: độ đậm của vệt sáng (0 lẫn vào màu mũi tên, 1 vàng hẳn)"), Range(0.1f, 1)] public float hintShineAlpha = 0.75f;

        [Header("Gold & Shop")]
        [Tooltip("Số vàng người chơi mới có sẵn"), Min(0)] public int startGold = 0;
        [Tooltip("Vàng thưởng khi thắng lần đầu một màn mà file màn không ghi \"gold\""), Min(0)] public int defaultLevelGold = 20;
        [Tooltip("Các món bán trong shop, theo thứ tự trên bảng. Mỗi món: loại booster, số cái, giá bằng vàng")]
        public List<ShopOffer> shopOffers = new List<ShopOffer>
        {
            new ShopOffer(Booster.Hint, 1, 25),
            new ShopOffer(Booster.Hint, 5, 100),
            new ShopOffer(Booster.Freeze, 1, 25),
            new ShopOffer(Booster.Freeze, 5, 100),
        };

        [Header("Guide")]
        [Tooltip("Ảnh bàn tay chỉ mũi tên ở màn hướng dẫn. Điểm pivot của ảnh là đầu ngón trỏ")]
        public Sprite guideHand;
        [Tooltip("Chiều cao bàn tay hướng dẫn, tính bằng ô"), Min(0.2f)] public float guideHandHeight = 1.6f;

        [Header("Pacing")]
        [Tooltip("Gỡ liên tiếp trong khoảng này thì âm cao dần, giây"), Min(0)] public float comboSeconds = 1.2f;
        [Tooltip("Âm cao thêm tối đa bao nhiêu nửa cung"), Min(0)] public int maxCombo = 10;
        [Tooltip("Thời gian bảng hiện ra, giây"), Min(0.01f)] public float introSeconds = 0.35f;
        [Tooltip("Chờ bao lâu mới hiện bảng thua, giây"), Min(0)] public float losePause = 0.6f;

        static GameConfig current;

        public static GameConfig Current => current ? current : current = Resources.Load<GameConfig>("GameConfig");

        /// <summary>Gold for winning this level the first time: its own "gold" field, or <see cref="defaultLevelGold"/> if it has none.</summary>
        public int GoldFor(LevelData level) => level.gold == LevelData.NoGold ? defaultLevelGold : level.gold;

        public bool HasArrowColor(string colorName) => arrowColors.Exists(c => c.name == colorName);

        public Color ColorOf(string colorName) =>
            HasArrowColor(colorName) ? arrowColors.Find(c => c.name == colorName).color : Palette.Ink;
    }
}
