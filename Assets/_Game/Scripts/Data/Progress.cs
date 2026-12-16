using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("ArrowOut.Tests.PlayMode")]

namespace ArrowOut.Data
{
    /// <summary>Nhớ màn nào đã thắng. Lưu theo tên file nên thêm màn mới không làm mất tiến độ cũ.</summary>
    public static class Progress
    {
        // Test đổi tiền tố để không đụng vào tiến độ thật của người chơi.
        internal static string KeyPrefix = "won.";

        public static bool IsWon(LevelFile level) => PlayerPrefs.GetInt(KeyPrefix + level.FileName, 0) == 1;

        public static void MarkWon(LevelFile level)
        {
            PlayerPrefs.SetInt(KeyPrefix + level.FileName, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Màn đầu luôn mở; màn sau mở khi đã thắng màn liền trước hoặc chính nó.</summary>
        public static bool IsUnlocked(IReadOnlyList<LevelFile> levels, int index) =>
            index == 0 || IsWon(levels[index - 1]) || IsWon(levels[index]);
    }
}
