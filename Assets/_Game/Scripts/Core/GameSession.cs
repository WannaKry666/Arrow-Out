using System;

namespace ArrowOut.Core
{
    public enum GameState { Ready, Playing, Paused, Won, Lost }

    public enum LoseReason { None, OutOfTime, OutOfHearts }

    public enum TapResult
    {
        Ignored,  // ô trống, vật cố định, hoặc ván không ở trạng thái đang chơi
        Blocked,  // nhấn sai, mất 1 tim
        Escaped
    }

    /// <summary>Một lượt chơi: đồng hồ, tim, gợi ý, thắng thua. Không biết gì về hình ảnh.</summary>
    public sealed class GameSession
    {
        ArrowGroup hinted;

        public GameSession(LevelData level)
        {
            LevelReport report = LevelValidator.Validate(level);
            if (!report.IsValid)
                throw new ArgumentException("Màn chơi có lỗi:\n" + string.Join("\n", report.Errors), nameof(level));

            Board = report.Board;
            TimeLeft = level.timeLimit;
            HeartsLeft = level.hearts;
            HintsLeft = level.hints;
        }

        public Board Board { get; }
        public GameState State { get; private set; } = GameState.Ready;
        public LoseReason LoseReason { get; private set; }
        public float TimeLeft { get; private set; }
        public int HeartsLeft { get; private set; }
        public int HintsLeft { get; private set; }

        /// <summary>Gọi khi bảng đã hiện xong; đồng hồ chạy từ đây.</summary>
        public void Begin()
        {
            if (State == GameState.Ready) State = GameState.Playing;
        }

        public void Pause()
        {
            if (State == GameState.Playing) State = GameState.Paused;
        }

        public void Resume()
        {
            if (State == GameState.Paused) State = GameState.Playing;
        }

        public void Tick(float seconds)
        {
            if (State != GameState.Playing) return;
            TimeLeft = Math.Max(0, TimeLeft - seconds);
            if (TimeLeft <= 0) Lose(LoseReason.OutOfTime);
        }

        /// <param name="arrow">Mũi tên bị nhấn, null nếu ô không có mũi tên.</param>
        public TapResult Tap(Cell cell, out Arrow arrow)
        {
            arrow = null;
            if (State != GameState.Playing) return TapResult.Ignored;
            arrow = Board.ArrowAt(cell);
            if (arrow == null) return TapResult.Ignored;

            if (!Board.CanEscape(arrow.Group))
            {
                HeartsLeft--;
                if (HeartsLeft == 0) Lose(LoseReason.OutOfHearts);
                return TapResult.Blocked;
            }

            // Ô được giải phóng ngay, không chờ hoạt ảnh chạy xong.
            Board.Remove(arrow.Group);
            if (Board.Remaining.Count == 0) State = GameState.Won;
            return TapResult.Escaped;
        }

        /// <summary>Trả về nhóm nên gỡ, hoặc null nếu hết lượt. Hỏi lại khi gợi ý cũ chưa dùng thì không tốn thêm lượt.</summary>
        public ArrowGroup UseHint()
        {
            if (State != GameState.Playing) return null;
            if (hinted != null && Board.ArrowAt(hinted.Arrows[0].Head) == hinted.Arrows[0]) return hinted;
            if (HintsLeft == 0) return null;
            HintsLeft--;
            hinted = HintPicker.Pick(Board);
            return hinted;
        }

        void Lose(LoseReason reason)
        {
            State = GameState.Lost;
            LoseReason = reason;
        }
    }
}
