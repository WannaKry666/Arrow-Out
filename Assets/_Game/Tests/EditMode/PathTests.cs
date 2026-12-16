using System.Linq;
using ArrowOut.Core;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class PathTests
    {
        static Route RouteOf(LevelData level)
        {
            LevelReport report = LevelValidator.Validate(level);
            Assert.That(report.Errors, Is.Empty);
            return report.Board.Remaining.SelectMany(g => g.Arrows).First(a => a.Id == "a").Route;
        }

        static string Cells(Route route) => string.Join(" ", route.Cells);

        [Test]
        public void Straight_LeavesInHeadDirection()
        {
            Route route = RouteOf(Make.Level(4, 3, Make.Arrow("a", 0, 0, "UR")));
            Assert.That(Cells(route), Is.EqualTo("(2,1) (3,1)"));
            Assert.That(route.ExitDir, Is.EqualTo(Dir.Right));
        }

        [TestCase("LU", "(2,1) (3,1) (3,2)", Dir.Up)]
        [TestCase("UL", "(2,1) (3,1) (3,2)", Dir.Up)]
        [TestCase("LD", "(2,1) (3,1) (3,0)", Dir.Down)]
        public void Corner_TurnsFromOneOpenSideToTheOther(string open, string cells, Dir exit)
        {
            Route route = RouteOf(Make.Level(4, 3, Make.Arrow("a", 0, 1, "R")).With(Make.Corner(3, 1, open)));
            Assert.That(Cells(route), Is.EqualTo(cells));
            Assert.That(route.ExitDir, Is.EqualTo(exit));
        }

        // Ống (2,0) -> (3,0) -> (3,1) -> (3,2): miệng thứ nhất mở sang trái, miệng thứ hai mở lên trên.
        [Test]
        public void Pipe_EnteredAtFirstMouth_LeavesFromSecond()
        {
            Route route = RouteOf(Make.Level(5, 5, Make.Arrow("a", 0, 0, "R")).With(Make.Pipe(2, 0, "RUU")));
            Assert.That(Cells(route), Is.EqualTo("(2,0) (3,0) (3,1) (3,2) (3,3) (3,4)"));
            Assert.That(route.ExitDir, Is.EqualTo(Dir.Up));
        }

        [Test]
        public void Pipe_EnteredAtSecondMouth_LeavesFromFirst()
        {
            Route route = RouteOf(Make.Level(5, 5, Make.Arrow("a", 3, 4, "D")).With(Make.Pipe(2, 0, "RUU")));
            Assert.That(Cells(route), Is.EqualTo("(3,2) (3,1) (3,0) (2,0) (1,0) (0,0)"));
            Assert.That(route.ExitDir, Is.EqualTo(Dir.Left));
        }
    }
}
