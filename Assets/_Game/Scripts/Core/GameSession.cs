using System;

namespace ArrowOut.Core
{
    public enum GameState { Ready, Playing, Paused, Won, Lost }

    public enum LoseReason { None, OutOfTime, OutOfHearts }

    public enum TapResult
    {
        Ignored,  // empty cell, or the round is not in the playing state
        Blocked,  // wrong tap, costs 1 heart
        Escaped
    }

    /// <summary>One play session: timer, hearts, hints, time freeze, win and loss. Knows nothing about visuals.
    /// Hints and freezes come from the player's own <see cref="BoosterStock"/>, not from the level.</summary>
    public sealed class GameSession
    {
        Arrow hinted;

        public GameSession(LevelData level, BoosterStock boosters)
        {
            Boosters = boosters ?? throw new ArgumentNullException(nameof(boosters));
            LevelReport report = LevelValidator.Validate(level);
            if (!report.IsValid)
                throw new ArgumentException("Màn chơi có lỗi:\n" + string.Join("\n", report.Errors), nameof(level));

            Board = report.Board;
            TimeLeft = level.timeLimit;
            HeartsLeft = level.hearts;
        }

        public Board Board { get; }
        public GameState State { get; private set; } = GameState.Ready;
        public LoseReason LoseReason { get; private set; }
        public float TimeLeft { get; private set; }
        public int HeartsLeft { get; private set; }
        public BoosterStock Boosters { get; }
        public int HintsLeft => Boosters.Hints;
        public int FreezesLeft => Boosters.Freezes;
        /// <summary>Seconds the timer stays frozen; 0 means it is running.</summary>
        public float FrozenFor { get; private set; }
        public bool IsFrozen => FrozenFor > 0;

        /// <summary>Call once the board has finished appearing; the timer starts from here.</summary>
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
            float frozen = Math.Min(FrozenFor, seconds);
            FrozenFor -= frozen;
            seconds -= frozen;
            TimeLeft = Math.Max(0, TimeLeft - seconds);
            if (TimeLeft <= 0) Lose(LoseReason.OutOfTime);
        }

        /// <param name="arrow">The tapped arrow, null if the cell has no arrow.</param>
        public TapResult Tap(Cell cell, out Arrow arrow)
        {
            arrow = null;
            if (State != GameState.Playing) return TapResult.Ignored;
            arrow = Board.ArrowAt(cell);
            if (arrow == null) return TapResult.Ignored;

            if (!Board.CanEscape(arrow))
            {
                HeartsLeft--;
                if (HeartsLeft == 0) Lose(LoseReason.OutOfHearts);
                return TapResult.Blocked;
            }

            // Cells are freed immediately, without waiting for the animation to finish.
            Board.Remove(arrow);
            if (Board.Remaining.Count == 0) State = GameState.Won;
            return TapResult.Escaped;
        }

        /// <summary>Returns the arrow to remove, or null if out of hints. Asking again while the previous hint is unused costs nothing.</summary>
        public Arrow UseHint()
        {
            if (State != GameState.Playing) return null;
            if (hinted != null && Board.ArrowAt(hinted.Head) == hinted) return hinted;
            if (!Boosters.TrySpend(Booster.Hint)) return null;
            hinted = HintPicker.Pick(Board);
            return hinted;
        }

        /// <summary>Freezes the timer. Returns false without using a charge if none are left or the timer is already frozen.</summary>
        public bool UseFreeze(float seconds)
        {
            if (State != GameState.Playing || IsFrozen || !Boosters.TrySpend(Booster.Freeze)) return false;
            FrozenFor = seconds;
            return true;
        }

        void Lose(LoseReason reason)
        {
            State = GameState.Lost;
            LoseReason = reason;
        }
    }
}
