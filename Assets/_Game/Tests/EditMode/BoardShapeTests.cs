using System;
using System.Linq;
using ArrowOut.Core;
using ArrowOut.Data;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class BoardShapeTests
    {
        static readonly ShapeKind[] Kinds = (ShapeKind[])Enum.GetValues(typeof(ShapeKind));

        // 5x5 diamond board, top row written first.
        static readonly string[] Diamond5 = { "..#..", ".###.", "#####", ".###.", "..#.." };

        [Test]
        public void KindNames_MatchEnum() => Assert.That(BoardShape.KindNames.Length, Is.EqualTo(Kinds.Length));

        [TestCaseSource(nameof(Kinds))]
        public void Preset_IsSymmetricAndNotEmpty(ShapeKind kind)
        {
            foreach ((int w, int h) in new[] { (6, 6), (9, 9), (10, 12), (20, 20) })
            {
                BoardShape s = BoardShape.Preset(kind, w, h);
                Assert.That(s.Count, Is.GreaterThan(w * h / 4), $"{kind} {w}x{h} has too few cells");
                foreach (Cell c in s.Cells())
                    Assert.That(s.Contains(new Cell(w - 1 - c.X, c.Y)), Is.True, $"{kind} {w}x{h} not left-right symmetric at {c}");
            }
        }

        [Test]
        public void Rectangle_IsFull_AndWritesNoMask()
        {
            BoardShape s = BoardShape.Preset(ShapeKind.Rectangle, 4, 3);
            Assert.That(s.IsFull, Is.True);
            Assert.That(s.ToMask(), Is.Null);
        }

        [Test]
        public void Heart_HasNotchOnTopAndPointAtBottom()
        {
            BoardShape s = BoardShape.Preset(ShapeKind.Heart, 9, 9);
            Assert.That(s.Contains(new Cell(4, 8)), Is.False, "middle of the top row is the dip");
            Assert.That(s.Contains(new Cell(2, 8)), Is.True, "two heart lobes on the top row");
            Assert.That(s.Contains(new Cell(4, 0)), Is.True, "heart tip in the middle of the bottom row");
            Assert.That(s.Contains(new Cell(0, 0)), Is.False);
        }

        [Test]
        public void Mask_RoundTrips()
        {
            BoardShape s = BoardShape.FromMask(Diamond5, 5, 5);
            Assert.That(s.Count, Is.EqualTo(13));
            Assert.That(s.Contains(new Cell(2, 4)), Is.True);  // top row
            Assert.That(s.Contains(new Cell(0, 4)), Is.False);
            Assert.That(s.ToMask(), Is.EqualTo(Diamond5));
        }

        [Test]
        public void Validator_RejectsArrowOutsideShape()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 0, 4, "R"));
            d.mask = Diamond5;
            LevelReport r = LevelValidator.Validate(d);
            Assert.That(r.IsValid, Is.False);
            Assert.That(r.Errors[0], Does.Contain("ngoài hình bảng"));
        }

        [Test]
        public void Validator_ArrowFliesOverHoles()
        {
            // Arrow pointing right, passing an empty cell on the right edge and leaving the frame.
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 1, 3, "R"));
            d.mask = Diamond5;
            LevelReport r = LevelValidator.Validate(d);
            Assert.That(r.IsValid, Is.True, string.Join(" ", r.Errors));
            Assert.That(r.Board.Shape.Count, Is.EqualTo(13));
        }

        [TestCase(new[] { "###", "###" }, "dòng")]
        [TestCase(new[] { "###", "##", "###" }, "dài")]
        [TestCase(new[] { "###", "#x#", "###" }, "chỉ được")]
        [TestCase(new[] { "...", "...", "..." }, "không có ô")]
        public void Validator_RejectsBadMask(string[] mask, string message)
        {
            LevelData d = Make.Level(3, 3, Make.Arrow("a1", 0, 0, "R"));
            d.mask = mask;
            LevelReport r = LevelValidator.Validate(d);
            Assert.That(r.Errors, Has.Some.Contains(message));
        }

        [Test]
        public void Writer_KeepsMask()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 1, 2, "RR"));
            d.mask = Diamond5;
            string json = LevelWriter.ToJson(d);
            Assert.That(json, Does.Contain("    \"..#..\",\n"));
            LevelData back = LevelRepository.Parse("x", json).Data;
            Assert.That(back.mask, Is.EqualTo(Diamond5));
            Assert.That(LevelWriter.ToJson(back), Is.EqualTo(json));
        }

        [Test]
        public void Editing_CannotDrawOutsideShape()
        {
            LevelData d = Make.Level(5, 5);
            d.mask = Diamond5;
            Assert.That(LevelEditing.Add(d, new[] { new Cell(0, 4), new Cell(1, 4) }, "blue"), Is.Null);
            Assert.That(LevelEditing.Add(d, new[] { new Cell(1, 2), new Cell(2, 2) }, "blue"), Is.Not.Null);
        }

        [Test]
        public void Editing_PaintCell()
        {
            LevelData d = Make.Level(3, 3, Make.Arrow("a1", 0, 0, "R"));
            Assert.That(LevelEditing.PaintCell(d, new Cell(0, 0), false), Is.False, "cell has an arrow");
            Assert.That(LevelEditing.PaintCell(d, new Cell(2, 2), false), Is.True);
            Assert.That(d.mask, Is.EqualTo(new[] { "##.", "###", "###" }));
            Assert.That(LevelEditing.PaintCell(d, new Cell(2, 2), true), Is.True);
            Assert.That(d.mask, Is.Null, "painting it full again goes back to a rectangle with no mask");
        }

        [Test]
        public void Editing_SetShape_RemovesArrowsOutside()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 0, 4, "R"), Make.Arrow("a2", 1, 2, "RR"));
            Assert.That(LevelEditing.SetShape(d, BoardShape.FromMask(Diamond5, 5, 5)), Is.EqualTo(new[] { "a1" }));
            Assert.That(d.arrows.Select(a => a.id), Is.EqualTo(new[] { "a2" }));
            Assert.That(d.mask, Is.EqualTo(Diamond5));
        }

        [Test]
        public void Editing_Resize_KeepsShape()
        {
            LevelData d = Make.Level(5, 5);
            d.mask = Diamond5;
            LevelEditing.Resize(d, 6, 4);
            Assert.That(d.mask, Is.EqualTo(new[] { ".###.#", "######", ".###.#", "..#..#" }));
        }

        [TestCase(ShapeKind.Heart)]
        [TestCase(ShapeKind.Diamond)]
        [TestCase(ShapeKind.Star)]
        [TestCase(ShapeKind.Ring)]
        public void Generator_PlacesArrowsInsideShape(ShapeKind kind)
        {
            var s = new GeneratorSettings
            {
                width = 10, height = 10, shape = kind.ToString(), arrowCount = 8, chain = 3, free = 3,
                minLength = 3, maxLength = 6, fill = 0.6f, seed = 3, candidates = 2, iterations = 3000,
            };
            Assert.That(s.Problems(), Is.Empty);
            var results = LevelGenerator.Generate(s);
            Assert.That(results, Is.Not.Empty);
            BoardShape shape = BoardShape.Preset(kind, 10, 10);
            foreach (GeneratedLevel g in results)
            {
                Assert.That(g.Level.mask, Is.EqualTo(shape.ToMask()));
                LevelReport r = LevelValidator.Validate(g.Level);
                Assert.That(r.IsValid, Is.True, string.Join(" ", r.Errors));
            }
        }

        [Test]
        public void Generator_FromShapedLevel_KeepsMask()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 1, 2, "RR"), Make.Arrow("a2", 2, 3, "U"));
            d.mask = Diamond5;
            Assume.That(LevelValidator.Validate(d).IsValid, Is.True);
            GeneratorSettings s = GeneratorSettings.FromLevel(d);
            Assert.That(s.shape, Is.EqualTo(GeneratorSettings.Custom));
            Assert.That(s.Shape().ToMask(), Is.EqualTo(Diamond5));
        }
    }
}
