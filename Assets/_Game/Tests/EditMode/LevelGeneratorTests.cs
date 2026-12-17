using System;
using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using ArrowOut.Data;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class LevelGeneratorTests
    {
        static readonly string[] Palette = { "blue", "red", "green", "yellow", "purple", "orange", "pink", "teal" };

        static GeneratorSettings Small(int seed = 1) => new GeneratorSettings
        {
            width = 6, height = 6, arrowCount = 6, chain = 3, free = 3,
            minLength = 3, maxLength = 5, minBends = 1, fill = 0.6f,
            seed = seed, candidates = 1, iterations = 1500, timeLimitSeconds = 60,
        };

        [Test]
        public void DefaultSettings_HaveNoProblems() => Assert.That(new GeneratorSettings().Problems(), Is.Empty);

        [TestCase("width", 1)]
        [TestCase("width", 21)]
        [TestCase("minLength", 1)]
        [TestCase("maxLength", 2)]   // below minLength 3
        [TestCase("minBends", 9)]    // max length 10 bends at most 8 times
        [TestCase("arrowCount", 40)] // 40 x 3 cells > 80 cells
        [TestCase("chain", 13)]
        [TestCase("free", 10)]       // 10 + 6 - 1 > 12
        [TestCase("longShare", 2)]   // above 100%
        [TestCase("wrap", -1)]
        public void BadSettings_AreReportedByField(string field, int value)
        {
            var s = new GeneratorSettings();
            System.Reflection.FieldInfo f = typeof(GeneratorSettings).GetField(field);
            f.SetValue(s, Convert.ChangeType(value, f.FieldType));
            Assert.That(s.Problems(), Has.Some.StartsWith(field + ":"));
            Assert.Throws<ArgumentException>(() => LevelGenerator.Generate(s));
        }

        [Test]
        public void ChainAndFree_MustAgree()
        {
            var s = new GeneratorSettings { arrowCount = 5, chain = 1, free = 3 };
            Assert.That(s.Problems(), Has.Some.StartsWith("chain:"));
            s = new GeneratorSettings { arrowCount = 5, chain = 2, free = 5 };
            Assert.That(s.Problems(), Has.Some.StartsWith("free:"));
        }

        [Test]
        public void SameSeed_SameLevel_DifferentSeed_DifferentLevel()
        {
            string a = LevelWriter.ToJson(LevelGenerator.Generate(Small(7), palette: Palette)[0].Level);
            string b = LevelWriter.ToJson(LevelGenerator.Generate(Small(7), palette: Palette)[0].Level);
            string c = LevelWriter.ToJson(LevelGenerator.Generate(Small(8), palette: Palette)[0].Level);
            Assert.That(a, Is.EqualTo(b));
            Assert.That(a, Is.Not.EqualTo(c));
        }

        [Test]
        public void HundredRuns_AreAllPlayable_AndRespectShapeRules()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                GeneratorSettings s = Small(seed);
                s.iterations = 400;
                foreach (GeneratedLevel g in LevelGenerator.Generate(s, palette: Palette))
                {
                    LevelReport r = LevelValidator.Validate(g.Level);
                    Assert.That(r.Errors, Is.Empty, $"seed {seed}");
                    foreach (ArrowData a in g.Level.arrows)
                    {
                        Assert.That(a.path.Length + 1, Is.InRange(s.minLength, s.maxLength), $"seed {seed} {a.id}");
                        Assert.That(GeneratorSettings.Bends(a.path), Is.GreaterThanOrEqualTo(s.minBends), $"seed {seed} {a.id}");
                        Assert.That(Palette, Does.Contain(a.color));
                    }
                    Assert.That((g.ArrowCount, g.Chain, g.Free), Is.EqualTo((r.ArrowCount, r.LongestChain, r.InitiallyFree)));
                }
            }
        }

        // A "like level N" preset must produce a level with metrics close to the original: full arrow count, chain and free count off by at most 1.
        static IEnumerable<TestCaseData> ShippedLevels() =>
            LevelRepository.ListAll().Take(5).Select(f => new TestCaseData(f.FileName, f.Data).SetName("LikeLevel_" + f.FileName));

        [TestCaseSource(nameof(ShippedLevels))]
        public void LikeLevel_HitsTargets(string file, LevelData level)
        {
            GeneratorSettings s = GeneratorSettings.FromLevel(level);
            s.candidates = 2;
            s.timeLimitSeconds = 60;
            GeneratedLevel best = LevelGenerator.Generate(s, palette: Palette)[0];

            Assert.That(best.ArrowCount, Is.EqualTo(s.arrowCount), file);
            Assert.That(Math.Abs(best.Chain - s.chain), Is.LessThanOrEqualTo(1), $"{file}: chain {best.Chain}, target {s.chain}");
            Assert.That(Math.Abs(best.Free - s.free), Is.LessThanOrEqualTo(1), $"{file}: free {best.Free}, target {s.free}");
            Assert.That((best.Level.width, best.Level.height), Is.EqualTo((level.width, level.height)));
        }

        [Test]
        public void FromLevel_CopiesMeasurements()
        {
            LevelData level = LevelRepository.ListAll().First().Data;
            GeneratorSettings s = GeneratorSettings.FromLevel(level);
            LevelReport r = LevelValidator.Validate(level);
            Assert.That((s.width, s.height, s.arrowCount, s.chain, s.free), Is.EqualTo((level.width, level.height, r.ArrowCount, r.LongestChain, r.InitiallyFree)));
            Assert.That(s.Problems(), Is.Empty);
        }

        [Test]
        public void LockedArrows_AreKeptAsIs()
        {
            var locked = new[]
            {
                new ArrowData { id = "giu1", x = 0, y = 0, path = "RRU", color = "pink" },
                new ArrowData { id = "giu2", x = 5, y = 5, path = "DL", color = "teal" },
            };
            GeneratedLevel g = LevelGenerator.Generate(Small(3), locked, Palette)[0];

            foreach (ArrowData l in locked)
            {
                ArrowData kept = g.Level.arrows.Single(a => a.id == l.id);
                Assert.That((kept.x, kept.y, kept.path, kept.color), Is.EqualTo((l.x, l.y, l.path, l.color)));
            }
            Assert.That(g.Level.arrows.Select(a => a.id).Distinct().Count(), Is.EqualTo(g.Level.arrows.Length), "unique ids");
            Assert.That(LevelValidator.Validate(g.Level).Errors, Is.Empty);
        }

        [Test]
        public void LockedArrows_ThatBlockEachOther_AreRefused()
        {
            var locked = new[]
            {
                new ArrowData { id = "a", x = 0, y = 2, path = "R" },
                new ArrowData { id = "b", x = 5, y = 2, path = "L" },
            };
            Assert.Throws<ArgumentException>(() => LevelGenerator.Generate(Small(), locked));
        }

        [Test]
        public void Progress_CanCancel()
        {
            GeneratorSettings s = Small();
            s.fill = 0.95f; // 6 arrows of at most 5 cells cannot fill 95% of the board, so the generator never stops early on hitting the target
            s.candidates = 4;
            s.iterations = 100000;
            int calls = 0;
            List<GeneratedLevel> result = LevelGenerator.Generate(s, palette: Palette, progress: f => ++calls < 3);
            Assert.That(calls, Is.LessThan(10));
            Assert.That(result.Count, Is.LessThanOrEqualTo(1), "stops at the first candidate");
        }

        // ---------- 100% fill ----------

        static GeneratorSettings Full(int seed = 1) => new GeneratorSettings
        {
            width = 6, height = 6, arrowCount = 7, chain = 3, free = 2,
            minLength = 3, maxLength = 8, minBends = 1, fill = 1f,
            seed = seed, candidates = 1, iterations = 6000, timeLimitSeconds = 60,
        };

        static void AssertCoversBoard(GeneratorSettings s, GeneratedLevel g, string label)
        {
            LevelReport r = LevelValidator.Validate(g.Level);
            Assert.That(r.Errors, Is.Empty, label);
            int cells = g.Level.arrows.Sum(a => a.path.Length + 1);
            Assert.That(cells, Is.EqualTo(BoardShape.Of(g.Level).Count), $"{label}: empty cells left");
            Assert.That(g.Fill, Is.EqualTo(1f), label);
            foreach (ArrowData a in g.Level.arrows)
                Assert.That(a.path.Length + 1, Is.InRange(s.minLength, s.maxLength), $"{label} {a.id}");
        }

        [Test]
        public void FullFill_TwentySeeds_CoverEveryCell_AndArePlayable()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                GeneratorSettings s = Full(seed);
                List<GeneratedLevel> result = LevelGenerator.Generate(s, palette: Palette);
                Assert.That(result, Is.Not.Empty, $"seed {seed}");
                AssertCoversBoard(s, result[0], $"seed {seed}");
            }
        }

        [Test]
        public void FullFill_HitsTargets_OnLargestBoard()
        {
            var s = new GeneratorSettings
            {
                width = 10, height = 13, arrowCount = 24, chain = 9, free = 2,
                minLength = 3, maxLength = 8, minBends = 1, fill = 1f,
                seed = 1, candidates = 1, iterations = 8000, timeLimitSeconds = 60,
            };
            GeneratedLevel g = LevelGenerator.Generate(s, palette: Palette)[0];
            AssertCoversBoard(s, g, "10x13");
            Assert.That(g.ArrowCount, Is.EqualTo(s.arrowCount));
            Assert.That(Math.Abs(g.Chain - s.chain), Is.LessThanOrEqualTo(1), $"chain {g.Chain}");
            Assert.That(Math.Abs(g.Free - s.free), Is.LessThanOrEqualTo(1), $"free {g.Free}");
        }

        [Test]
        public void FullFill_WorksOnShapedBoard()
        {
            GeneratorSettings s = Full();
            s.width = 9;
            s.height = 9;
            s.shape = nameof(ShapeKind.Diamond);
            s.arrowCount = 9;
            s.chain = 4;
            List<GeneratedLevel> result = LevelGenerator.Generate(s, palette: Palette);
            Assert.That(result, Is.Not.Empty);
            AssertCoversBoard(s, result[0], "diamond");
        }

        [Test]
        public void FullFill_KeepsLockedArrows()
        {
            var locked = new[] { new ArrowData { id = "giu1", x = 0, y = 0, path = "RRU", color = "pink" } };
            GeneratorSettings s = Full(3);
            GeneratedLevel g = LevelGenerator.Generate(s, locked, Palette)[0];
            AssertCoversBoard(s, g, "locked");
            ArrowData kept = g.Level.arrows.Single(a => a.id == "giu1");
            Assert.That((kept.x, kept.y, kept.path, kept.color), Is.EqualTo((0, 0, "RRU", "pink")));
        }

        [Test]
        public void FullFill_TooFewArrowsToCoverBoard_IsReported()
        {
            GeneratorSettings s = Full();
            s.arrowCount = 4; // 4 x 8 cells < 36 cells
            s.free = 2;
            Assert.That(s.Problems(), Has.Some.StartsWith("arrowCount:"));
        }
    
        // ---------- Long arrows that wrap around others ----------

        static LevelData Board(int w, int h, params ArrowData[] arrows) => new LevelData { width = w, height = h, arrows = arrows };

        [Test]
        public void LongLength_GrowsWithBoard()
        {
            Assert.That(ArrowLayout.LongLength(5, 5), Is.EqualTo(4));
            Assert.That(ArrowLayout.LongLength(10, 9), Is.EqualTo(5));
            Assert.That(ArrowLayout.LongLength(12, 16), Is.EqualTo(6));
        }

        [Test]
        public void ArrowInsideU_IsWrapped_ArrowBesideLine_IsNot()
        {
            // U around (1,1): up the left side, across the top, down the right side.
            var u = new ArrowData { id = "u", x = 0, y = 0, path = "UURRDD" };
            var inside = new ArrowData { id = "in", x = 1, y = 0, path = "U" };
            LayoutLook look = ArrowLayout.Measure(Board(5, 5, u, inside));
            Assert.That(look.Wrapped, Is.EqualTo(1));
            Assert.That(look.Long, Is.EqualTo(1), "the U has 7 cells, the inner arrow 2");

            var line = new ArrowData { id = "line", x = 0, y = 2, path = "RRRR" };
            var below = new ArrowData { id = "below", x = 1, y = 1, path = "R" };
            Assert.That(ArrowLayout.Measure(Board(5, 5, line, below)).Wrapped, Is.EqualTo(0));
        }

        [Test]
        public void LongShareTooHighForBoard_IsReported()
        {
            var s = new GeneratorSettings { width = 6, height = 6, arrowCount = 10, minLength = 3, maxLength = 8, longShare = 1f, chain = 3, free = 3 };
            Assert.That(s.Problems(), Has.Some.StartsWith("longShare:"), "10 arrows of at least 4 cells do not fit 36 cells");
            s.longShare = 0.7f;
            s.maxLength = 3;
            Assert.That(s.Problems(), Has.Some.StartsWith("maxLength:"), "long arrows need at least 4 cells");
        }

        [Test]
        public void FullFill_MostlyLongArrows_SomeWrapped_AndPlayable()
        {
            for (int seed = 1; seed <= 5; seed++)
            {
                var s = new GeneratorSettings
                {
                    width = 10, height = 12, arrowCount = 14, chain = 5, free = 3,
                    minLength = 3, maxLength = 14, minBends = 1, fill = 1f, longShare = 0.7f, wrap = 0.3f,
                    seed = seed, candidates = 1, iterations = 6000, timeLimitSeconds = 60,
                };
                GeneratedLevel g = LevelGenerator.Generate(s, palette: Palette)[0];
                AssertCoversBoard(s, g, $"seed {seed}");
                Assert.That(g.Look.LongShare, Is.GreaterThanOrEqualTo(0.6f), $"seed {seed}: long {g.Look.Long}/{g.Look.Count}");
                Assert.That(g.Look.WrapShare, Is.GreaterThanOrEqualTo(0.2f), $"seed {seed}: wrapped {g.Look.Wrapped}/{g.Look.Count}");
            }
        }

        [Test]
        public void ZeroShares_TurnTheRuleOff()
        {
            GeneratorSettings s = Full(2);
            s.longShare = 0;
            s.wrap = 0;
            GeneratedLevel g = LevelGenerator.Generate(s, palette: Palette)[0];
            AssertCoversBoard(s, g, "rule off");
        }
    }
}
