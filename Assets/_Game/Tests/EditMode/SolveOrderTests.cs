using System.Linq;
using ArrowOut.Core;
using ArrowOut.Data;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class SolveOrderTests
    {
        static string Ids(System.Collections.Generic.IEnumerable<Arrow> arrows) => string.Join(" ", arrows.Select(a => a.Id));

        [Test]
        public void Rounds_FollowTheChain()
        {
            // c waits for b, b waits for a; d is free.
            LevelReport r = LevelValidator.Validate(Make.Level(6, 3,
                Make.Arrow("c", 0, 0, "R"), Make.Arrow("b", 2, 0, "R"), Make.Arrow("a", 4, 0, "R"),
                Make.Arrow("d", 0, 2, "R")));
            SolveOrder o = r.Order;

            Assert.That(o.Solvable);
            Assert.That(o.Rounds.Select(Ids), Is.EqualTo(new[] { "a d", "b", "c" }));
            Assert.That(Ids(o.Sequence), Is.EqualTo("a d b c"));
            Arrow c = r.Board.Remaining.First(a => a.Id == "c");
            Assert.That(o.RoundOf(c), Is.EqualTo(3));
            Assert.That(o.Rounds.Count, Is.EqualTo(r.LongestChain));
        }

        [Test]
        public void Cycle_ListsStuckArrows_EvenThoughLevelIsInvalid()
        {
            // a and b block each other; c can move; e is behind a so it is stuck too.
            LevelReport r = LevelValidator.Validate(Make.Level(6, 4,
                Make.Arrow("e", 2, 0, "LU"), Make.Arrow("a", 0, 2, "R"), Make.Arrow("b", 5, 2, "L"),
                Make.Arrow("c", 0, 3, "R")));

            Assert.That(r.IsValid, Is.False);
            Assert.That(r.Order.Solvable, Is.False);
            Assert.That(Ids(r.Order.Stuck), Is.EqualTo("e a b"));
            Assert.That(Ids(r.Order.Sequence), Is.EqualTo("c"));
            Assert.That(r.Order.RoundOf(r.Order.Stuck[0]), Is.EqualTo(-1));
        }

        [Test]
        public void LayoutErrors_GiveNoOrder() =>
            Assert.That(LevelValidator.Validate(Make.Level(3, 3, Make.Arrow("a", 2, 0, "R"))).Order, Is.Null);

        // The number of rounds must match the blocking chain PLAN.md lists for each level.
        [Test]
        public void ShippedLevels_MatchPlannedChains()
        {
            int[] chains = LevelRepository.ListAll().Take(5).Select(f => LevelValidator.Validate(f.Data).Order.Rounds.Count).ToArray();
            Assert.That(chains, Is.EqualTo(new[] { 3, 4, 7, 10, 13 }));
        }
    }
}
