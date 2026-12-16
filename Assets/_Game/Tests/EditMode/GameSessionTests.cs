using System;
using ArrowOut.Core;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class GameSessionTests
    {
        // a ở (0,0)-(1,0) bị b ở (3,0)-(4,0) chặn; cả hai đi sang phải.
        static LevelData Chain() => Make.Level(6, 2, Make.Arrow("a", 0, 0, "R"), Make.Arrow("b", 3, 0, "R"));

        [Test]
        public void RemovingBlocker_FreesTheNext_AndClearingBoardWins()
        {
            GameSession s = Make.Playing(Chain());
            Assert.That(s.Tap(new Cell(3, 0), out Arrow first), Is.EqualTo(TapResult.Escaped));
            Assert.That(first.Id, Is.EqualTo("b"));
            Assert.That(s.State, Is.EqualTo(GameState.Playing));
            Assert.That(s.Tap(new Cell(0, 0), out _), Is.EqualTo(TapResult.Escaped));
            Assert.That(s.State, Is.EqualTo(GameState.Won));
            Assert.That(s.HeartsLeft, Is.EqualTo(3));
        }

        [Test]
        public void BlockedTap_CostsOneHeart_NotTime()
        {
            GameSession s = Make.Playing(Chain());
            Assert.That(s.Tap(new Cell(1, 0), out Arrow arrow), Is.EqualTo(TapResult.Blocked));
            Assert.That(s.Board.FreeSteps(arrow), Is.EqualTo(1));
            Assert.That(s.HeartsLeft, Is.EqualTo(2));
            Assert.That(s.TimeLeft, Is.EqualTo(10));
            Assert.That(s.Board.ArrowsLeft, Is.EqualTo(2));
        }

        [Test]
        public void ThirdBlockedTap_Loses()
        {
            GameSession s = Make.Playing(Chain());
            s.Tap(new Cell(0, 0), out _);
            s.Tap(new Cell(0, 0), out _);
            Assert.That(s.State, Is.EqualTo(GameState.Playing));
            s.Tap(new Cell(0, 0), out _);
            Assert.That(s.State, Is.EqualTo(GameState.Lost));
            Assert.That(s.LoseReason, Is.EqualTo(LoseReason.OutOfHearts));
            Assert.That(s.Tap(new Cell(3, 0), out _), Is.EqualTo(TapResult.Ignored));
        }

        [Test]
        public void EmptyCellAndObstacles_CostNothing()
        {
            GameSession s = Make.Playing(Make.Level(5, 5, Make.Arrow("a", 0, 0, "R"))
                .With(Make.Corner(4, 4, "LD")).With(Make.Pipe(0, 3, "R")));
            foreach (Cell c in new[] { new Cell(2, 2), new Cell(4, 4), new Cell(0, 3), new Cell(-1, 9) })
                Assert.That(s.Tap(c, out _), Is.EqualTo(TapResult.Ignored));
            Assert.That(s.HeartsLeft, Is.EqualTo(3));
        }

        [Test]
        public void LinkedPair_BlockedTogether_CostsOneHeart_ThenLeavesTogether()
        {
            LevelData level = Make.Level(6, 3,
                Make.Arrow("a", 0, 0, "R"), Make.Arrow("p", 0, 2, "R"), Make.Arrow("b", 3, 0, "R")).Linked("a", "p");
            GameSession s = Make.Playing(level);

            // p trống đường nhưng a thì không.
            Assert.That(s.Tap(new Cell(0, 2), out _), Is.EqualTo(TapResult.Blocked));
            Assert.That(s.HeartsLeft, Is.EqualTo(2));

            s.Tap(new Cell(3, 0), out _);
            Assert.That(s.Tap(new Cell(0, 2), out _), Is.EqualTo(TapResult.Escaped));
            Assert.That(s.Board.ArrowsLeft, Is.Zero);
            Assert.That(s.State, Is.EqualTo(GameState.Won));
        }

        [Test]
        public void Timer_RunsOnlyWhilePlaying_AndLosesAtZero()
        {
            var s = new GameSession(Chain());
            s.Tick(5);
            Assert.That(s.TimeLeft, Is.EqualTo(10), "chưa bắt đầu");
            s.Begin();
            s.Tick(4);
            s.Pause();
            s.Tick(100);
            Assert.That(s.Tap(new Cell(3, 0), out _), Is.EqualTo(TapResult.Ignored), "đang tạm dừng");
            s.Resume();
            Assert.That(s.TimeLeft, Is.EqualTo(6));
            s.Tick(7);
            Assert.That(s.TimeLeft, Is.Zero);
            Assert.That(s.State, Is.EqualTo(GameState.Lost));
            Assert.That(s.LoseReason, Is.EqualTo(LoseReason.OutOfTime));
        }

        [Test]
        public void Hint_PicksFreeArrowBlockingTheMost()
        {
            // free không cản ai; b cản a1 và a2.
            LevelData level = Make.Level(6, 4, Make.Arrow("free", 0, 3, "R"),
                Make.Arrow("a1", 0, 0, "R"), Make.Arrow("a2", 0, 1, "R"), Make.Arrow("b", 4, 0, "U"));
            Assert.That(Make.Playing(level).UseHint().Arrows[0].Id, Is.EqualTo("b"));
        }

        [Test]
        public void Hint_RepeatedBeforeUse_IsFree_ThenRunsOut()
        {
            GameSession s = Make.Playing(Chain());
            ArrowGroup hint = s.UseHint();
            Assert.That(hint.Arrows[0].Id, Is.EqualTo("b"));
            Assert.That(s.UseHint(), Is.SameAs(hint));
            Assert.That(s.HintsLeft, Is.Zero);
            s.Tap(new Cell(3, 0), out _);
            Assert.That(s.UseHint(), Is.Null);
            Assert.That(s.HeartsLeft, Is.EqualTo(3));
        }

        [Test]
        public void InvalidLevel_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new GameSession(Make.Level(3, 3)));
        }
    }
}
