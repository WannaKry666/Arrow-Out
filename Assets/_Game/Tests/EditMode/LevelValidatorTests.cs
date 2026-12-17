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
            // c waits for b, b waits for a; d is free.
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
        public void ArrowPointsAtOwnBody() =>
            AssertError(Make.Level(5, 5, Make.Arrow("a", 0, 0, "RRRUULLD")), "tự chặn đường");

        [Test]
        public void MutualBlock()
        {
            AssertError(Make.Level(6, 1, Make.Arrow("a", 0, 0, "R"), Make.Arrow("b", 5, 0, "L")), "Màn không giải được");
        }

        [Test]
        public void DuplicateId() => AssertError(
            Make.Level(4, 4, Make.Arrow("a", 0, 0, "R"), Make.Arrow("a", 0, 1, "R")), "id bị trùng");

        [TestCase("")]
        [TestCase(null)]
        [TestCase("RX")]
        [TestCase("r")]
        public void BadPath(string path) => AssertError(Make.Level(4, 4, Make.Arrow("a", 0, 0, path)), "path =");

        static readonly TestCaseData[] BadSettings =
        {
            new TestCaseData((Action<LevelData>)(l => l.timeLimit = 0), "timeLimit").SetName("NoTime"),
            new TestCaseData((Action<LevelData>)(l => l.hearts = 0), "hearts").SetName("NoHearts"),
            new TestCaseData((Action<LevelData>)(l => l.gold = -5), "gold").SetName("NegativeGold"),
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
