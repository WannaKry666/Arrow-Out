using System.Linq;

namespace ArrowOut.Core
{
    public static class HintPicker
    {
        /// <summary>Nhóm đang đi được và cản nhiều mũi tên khác nhất. Null khi bảng đã trống.</summary>
        public static ArrowGroup Pick(Board board)
        {
            ArrowGroup best = null;
            int bestScore = -1;
            foreach (ArrowGroup g in board.Remaining)
            {
                if (!board.CanEscape(g)) continue;
                int score = board.Remaining.Where(other => other.Blockers.Contains(g)).Sum(other => other.Arrows.Count);
                if (score <= bestScore) continue;
                best = g;
                bestScore = score;
            }
            return best;
        }
    }
}
