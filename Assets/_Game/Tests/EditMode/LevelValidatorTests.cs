using System;
using ArrowOut.Core;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class LevelValidatorTests
    {
        static void AssertError(LevelData level, string expected)
        {
            LevelReport report = LevelValidator.Validate(level);
            Assert.That(report.Errors, Has.Some.Contains(expected));
            Assert.That(report.Board, Is.Null);
        }

        static LevelData Simple() => Make.Level(4, 4, Make.Arrow("a", 0, 0, "R"));

        [Test]
        public void ValidLevel_ReportsDifficulty()
        {
            // c chờ b, b chờ a; d tự do.
            LevelReport report = LevelValidator.Validate(Make.Level(6, 3,
                Make.Arrow("c", 0, 0, "R"), Make.Arrow("b", 2, 0, "R"), Make.Arrow("a", 4, 0, "R"),
                Make.Arrow("d", 0, 2, "R")));
            Assert.That(report.Errors, Is.Empty);
            Assert.That(report.ArrowCount, Is.EqualTo(4));
            Assert.That(report.LongestChain, Is.EqualTo(3));
            Assert.That(report.InitiallyFree, Is.EqualTo(2));
        }

        [Test]
        public void OutsideBoard() => AssertError(Make.Level(3, 3, Make.Arrow("a", 2, 0, "R")), "(3,0) nằm ngoài bảng");

        [Test]
        public void OverlappingArrows() => AssertError(
            Make.Level(4, 4, Make.Arrow("a", 0, 0, "R"), Make.Arrow("b", 1, 0, "U")), "chồng lên Mũi tên a");

        [Test]
        public void ArrowOverlapsItself() => AssertError(Make.Level(4, 4, Make.Arrow("a", 0, 0, "RL")), "tự đè lên mình");

        [Test]
        public void ArrowOnCorner() => AssertError(Simple().With(Make.Corner(1, 0, "LU")), "chồng lên Góc");

        [Test]
        public void ArrowOnPipe() => AssertError(Simple().With(Make.Pipe(1, 0, "U")), "chồng lên Ống");

        [Test]
        public void CornerClosedSide() => AssertError(Simple().With(Make.Corner(3, 0, "RU")), "không bao giờ thoát");

        [Test]
        public void PipeSide() => AssertError(Simple().With(Make.Pipe(3, 0, "U")), "không bao giờ thoát");

        [Test]
        public void ArrowPointsAtOwnBody() =>
            AssertError(Make.Level(5, 5, Make.Arrow("a", 0, 0, "RRRUULLD")), "tự chặn đường");

        [Test]
        public void CornersLeadBackToStart() => AssertError(
            Make.Level(4, 3, Make.Arrow("a", 1, 0, "R")).With(
                Make.Corner(3, 0, "LU"), Make.Corner(3, 2, "DL"), Make.Corner(0, 2, "RD"), Make.Corner(0, 0, "UR")),
            "tự chặn đường");

        [Test]
        public void ArrowRunsIntoItselfWhileMoving()
        {
            // Ba góc đưa đầu mũi tên về cắt ngang đường vừa đi khi thân dài còn đang kéo qua.
            LevelData level = Make.Level(8, 4, Make.Arrow("a", 0, 1, "RRRR"))
                .With(Make.Corner(7, 1, "LU"), Make.Corner(7, 2, "DL"), Make.Corner(6, 2, "RD"));
            AssertError(level, "tự chặn đường");
        }

        [Test]
        public void ShortArrowMayCrossItsOwnTrail()
        {
            LevelData level = Make.Level(8, 4, Make.Arrow("a", 0, 1, "R"))
                .With(Make.Corner(7, 1, "LU"), Make.Corner(7, 2, "DL"), Make.Corner(6, 2, "RD"));
            Assert.That(LevelValidator.Validate(level).Errors, Is.Empty);
        }

        [Test]
        public void MutualBlock()
        {
            AssertError(Make.Level(6, 1, Make.Arrow("a", 0, 0, "R"), Make.Arrow("b", 5, 0, "L")), "Màn không giải được");
        }

        [Test]
        public void LinkedPairInEachOthersWay() => AssertError(
            Make.Level(6, 2, Make.Arrow("a", 0, 0, "R"), Make.Arrow("b", 3, 0, "R")).Linked("a", "b"),
            "cản đường nhau");

        [Test]
        public void LinkTurnsSolvableLevelIntoDeadlock()
        {
            // Riêng lẻ: gỡ d, rồi c, rồi a. Nối a với d thì c chờ d còn a chờ c.
            ArrowData[] arrows =
            {
                Make.Arrow("a", 0, 0, "R"), Make.Arrow("c", 3, 0, "U"), Make.Arrow("d", 3, 3, "R")
            };
            AssertError(Make.Level(6, 5, arrows).Linked("a", "d"), "Màn không giải được");
        }

        [Test]
        public void UnknownLink() => AssertError(Simple().Linked("a", "zz"), "không tìm thấy");

        [Test]
        public void SelfLink() => AssertError(Simple().Linked("a", "a"), "chính nó");

        [Test]
        public void ArrowInTwoLinks()
        {
            LevelData level = Make.Level(4, 4,
                Make.Arrow("a", 0, 0, "R"), Make.Arrow("b", 0, 1, "R"), Make.Arrow("c", 0, 2, "R"));
            level.links = new[] { new LinkData { a = "a", b = "b" }, new LinkData { a = "b", b = "c" } };
            AssertError(level, "một cặp");
        }

        [Test]
        public void DuplicateId() => AssertError(
            Make.Level(4, 4, Make.Arrow("a", 0, 0, "R"), Make.Arrow("a", 0, 1, "R")), "id bị trùng");

        [TestCase("")]
        [TestCase(null)]
        [TestCase("RX")]
        [TestCase("r")]
        public void BadPath(string path) => AssertError(Make.Level(4, 4, Make.Arrow("a", 0, 0, path)), "path =");

        [TestCase("LR")]
        [TestCase("L")]
        [TestCase("LUR")]
        [TestCase(null)]
        public void BadCorner(string open) => AssertError(Simple().With(Make.Corner(3, 3, open)), "vuông góc");

        static readonly TestCaseData[] BadSettings =
        {
            new TestCaseData((Action<LevelData>)(l => l.timeLimit = 0), "timeLimit").SetName("NoTime"),
            new TestCaseData((Action<LevelData>)(l => l.hearts = 0), "hearts").SetName("NoHearts"),
            new TestCaseData((Action<LevelData>)(l => l.hints = -1), "hints").SetName("NegativeHints"),
            new TestCaseData((Action<LevelData>)(l => l.width = 0), "Kích thước").SetName("NoWidth"),
            new TestCaseData((Action<LevelData>)(l => l.arrows = null), "không có mũi tên").SetName("NoArrows")
        };

        [TestCaseSource(nameof(BadSettings))]
        public void BadSetting(Action<LevelData> change, string expected)
        {
            LevelData level = Simple();
            change(level);
            AssertError(level, expected);
        }
    }
}
