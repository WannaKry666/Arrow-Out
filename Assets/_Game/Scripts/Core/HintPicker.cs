using System.Linq;

namespace ArrowOut.Core
{
    public static class HintPicker
    {
        /// <summary>The free arrow that blocks the most other arrows. Null when the board is empty.</summary>
        public static Arrow Pick(Board board)
        {
            Arrow best = null;
            int bestScore = -1;
            foreach (Arrow a in board.Remaining)
            {
                if (!board.CanEscape(a)) continue;
                int score = board.Remaining.Count(other => other.Blockers.Contains(a));
                if (score <= bestScore) continue;
                best = a;
                bestScore = score;
            }
            return best;
        }
    }
}
