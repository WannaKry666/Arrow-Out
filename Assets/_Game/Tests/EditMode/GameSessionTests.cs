using System;
using ArrowOut.Core;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class GameSessionTests
    {
        // a at (0,0)-(1,0) is blocked by b at (3,0)-(4,0); both go right.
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
        public void EmptyCell_CostsNothing()
        {
            GameSession s = Make.Playing(Make.Level(5, 5, Make.Arrow("a", 0, 0, "R")));
            foreach (Cell c in new[] { new Cell(2, 2), new Cell(-1, 9) })
                Assert.That(s.Tap(c, out _), Is.EqualTo(TapResult.Ignored));
            Assert.That(s.HeartsLeft, Is.EqualTo(3));
        }

        [Test]
        public void Timer_RunsOnlyWhilePlaying_AndLosesAtZero()
        {
            var s = new GameSession(Chain(), new BoosterStock(1, 1));
            s.Tick(5);
            Assert.That(s.TimeLeft, Is.EqualTo(10), "not started");
            s.Begin();
            s.Tick(4);
            s.Pause();
            s.Tick(100);
            Assert.That(s.Tap(new Cell(3, 0), out _), Is.EqualTo(TapResult.Ignored), "paused");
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
            // free blocks nobody; b blocks a1 and a2.
            LevelData level = Make.Level(6, 4, Make.Arrow("free", 0, 3, "R"),
                Make.Arrow("a1", 0, 0, "R"), Make.Arrow("a2", 0, 1, "R"), Make.Arrow("b", 4, 0, "U"));
            Assert.That(Make.Playing(level).UseHint().Id, Is.EqualTo("b"));
        }

        [Test]
        public void Hint_RepeatedBeforeUse_IsFree_ThenRunsOut()
        {
            GameSession s = Make.Playing(Chain());
            Arrow hint = s.UseHint();
            Assert.That(hint.Id, Is.EqualTo("b"));
            Assert.That(s.UseHint(), Is.SameAs(hint));
            Assert.That(s.HintsLeft, Is.Zero);
            s.Tap(new Cell(3, 0), out _);
            Assert.That(s.UseHint(), Is.Null);
            Assert.That(s.HeartsLeft, Is.EqualTo(3));
        }

        [Test]
        public void Freeze_HoldsClock_ThenClockRunsAgain()
        {
            GameSession s = Make.Playing(Chain());
            Assert.That(s.UseFreeze(10), Is.True);
            s.Tick(6);
            Assert.That((s.IsFrozen, s.FrozenFor, s.TimeLeft), Is.EqualTo((true, 4f, 10f)));
            s.Tick(5); // 4 frozen seconds left, 1 second taken from play time
            Assert.That((s.IsFrozen, s.TimeLeft), Is.EqualTo((false, 9f)));
        }

        [Test]
        public void Freeze_WhileFrozenOrUsedUp_IsRefused()
        {
            GameSession s = Make.Playing(Chain(), new BoosterStock(0, 2));
            s.UseFreeze(5);
            Assert.That(s.UseFreeze(5), Is.False, "already frozen");
            Assert.That((s.FreezesLeft, s.FrozenFor), Is.EqualTo((1, 5f)));
            s.Tick(5);
            Assert.That(s.UseFreeze(5), Is.True);
            s.Tick(5);
            Assert.That(s.UseFreeze(5), Is.False, "out of charges");
        }

        [Test]
        public void Freeze_DoesNotRunOut_WhilePaused()
        {
            GameSession s = Make.Playing(Chain());
            s.UseFreeze(5);
            s.Pause();
            s.Tick(100);
            s.Resume();
            Assert.That(s.FrozenFor, Is.EqualTo(5));
        }

        [Test]
        public void Freeze_StillAllowsTapsHintsAndLosingHearts()
        {
            GameSession s = Make.Playing(Chain());
            s.UseFreeze(5);
            Assert.That(s.Tap(new Cell(0, 0), out _), Is.EqualTo(TapResult.Blocked));
            Assert.That(s.HeartsLeft, Is.EqualTo(2));
            Assert.That(s.Tap(s.UseHint().Head, out _), Is.EqualTo(TapResult.Escaped));
        }

        [Test]
        public void InvalidLevel_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new GameSession(Make.Level(3, 3), new BoosterStock(1, 1)));
        }

        [Test]
        public void Boosters_AreThePlayers_NotTheLevels()
        {
            var stock = new BoosterStock(2, 1);
            GameSession first = Make.Playing(Chain(), stock);
            first.UseHint();
            first.UseFreeze(5);
            Assert.That((stock.Hints, stock.Freezes), Is.EqualTo((1, 0)));

            // Replaying or moving to another level does not refill them.
            GameSession again = Make.Playing(Chain(), stock);
            Assert.That((again.HintsLeft, again.FreezesLeft), Is.EqualTo((1, 0)));
            Assert.That(again.UseFreeze(5), Is.False);
            Assert.That(again.UseHint(), Is.Not.Null);
            Assert.That(again.UseHint(), Is.Not.Null, "same hint again while unused is free");
            Assert.That(stock.Hints, Is.Zero);
        }

        [Test]
        public void Boosters_CanBeTopped_UpLater()
        {
            var stock = new BoosterStock(0, 0);
            GameSession s = Make.Playing(Chain(), stock);
            Assert.That(s.UseHint(), Is.Null);
            stock.Add(Booster.Hint, 2);
            Assert.That(s.UseHint(), Is.Not.Null);
            Assert.That(s.HintsLeft, Is.EqualTo(1));
        }
    }
}
