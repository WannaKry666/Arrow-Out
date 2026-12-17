using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class PathTests
    {
        static IReadOnlyList<Cell> RouteOf(LevelData level)
        {
            LevelReport report = LevelValidator.Validate(level);
            Assert.That(report.Errors, Is.Empty);
            return report.Board.Remaining.First(a => a.Id == "a").Route;
        }

        [Test]
        public void Straight_LeavesInHeadDirection()
        {
            IReadOnlyList<Cell> route = RouteOf(Make.Level(4, 3, Make.Arrow("a", 0, 0, "UR")));
            Assert.That(string.Join(" ", route), Is.EqualTo("(2,1) (3,1)"));
        }
    }
}
