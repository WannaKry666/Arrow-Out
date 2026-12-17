using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class LevelEditingTests
    {
        static readonly string[] Palette = { "blue", "red", "green" };

        static List<Cell> C(params (int x, int y)[] cells) => cells.Select(c => new Cell(c.x, c.y)).ToList();

        static ArrowData Only(LevelData d) => d.arrows.Single();

        [Test]
        public void PathFromCells_ReadsStepsAndRejectsGaps()
        {
            Assert.That(LevelEditing.PathFromCells(C((1, 1), (2, 1), (3, 1), (3, 2))), Is.EqualTo("RRU"));
            Assert.That(LevelEditing.PathFromCells(C((0, 0), (2, 0))), Is.Null, "two cells not adjacent");
            Assert.That(LevelEditing.PathFromCells(C((0, 0))), Is.Null, "one cell is not an arrow yet");
        }

        [Test]
        public void Add_CreatesArrowWithNextId()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a7", 0, 4, "R"));
            ArrowData a = LevelEditing.Add(d, C((1, 1), (2, 1), (2, 2)), "red");

            Assert.That((a.id, a.x, a.y, a.path, a.color), Is.EqualTo(("a8", 1, 1, "RU", "red")));
            Assert.That(d.arrows, Has.Length.EqualTo(2));
            Assert.That(LevelValidator.Validate(d).Errors, Is.Empty);
        }

        [Test]
        public void Add_RefusesOverlapOutsideAndSelfCrossing()
        {
            LevelData d = Make.Level(4, 4, Make.Arrow("a1", 0, 0, "R"));
            Assert.That(LevelEditing.Add(d, C((1, 1), (1, 0)), "red"), Is.Null, "overlaps a1");
            Assert.That(LevelEditing.Add(d, C((3, 3), (4, 3)), "red"), Is.Null, "off the board");
            Assert.That(LevelEditing.Add(d, C((2, 2), (3, 2), (2, 2)), "red"), Is.Null, "overlaps itself");
            Assert.That(d.arrows, Has.Length.EqualTo(1));
        }

        [Test]
        public void Remove_DropsOnlyThatArrow()
        {
            LevelData d = Make.Level(4, 4, Make.Arrow("a1", 0, 0, "R"), Make.Arrow("a2", 0, 2, "R"));
            Assert.That(LevelEditing.Remove(d, "a1"));
            Assert.That(d.arrows.Select(a => a.id), Is.EqualTo(new[] { "a2" }));
            Assert.That(LevelEditing.Remove(d, "khong-co"), Is.False);
        }

        [Test]
        public void Move_ShiftsWholeArrow_UnlessBlocked()
        {
            LevelData d = Make.Level(4, 4, Make.Arrow("a1", 0, 0, "RU"), Make.Arrow("a2", 2, 0, "U"));
            Assert.That(LevelEditing.Move(d, "a1", Dir.Up));
            Assert.That((d.arrows[0].x, d.arrows[0].y, d.arrows[0].path), Is.EqualTo((0, 1, "RU")));

            Assert.That(LevelEditing.Move(d, "a1", Dir.Left), Is.False, "off the board");
            Assert.That(LevelEditing.Move(d, "a2", Dir.Left), Is.False, "overlaps a1");
            Assert.That(LevelEditing.Move(d, "a2", Dir.Up), "its own cells do not count as blocking");
        }

        [Test]
        public void Reverse_SwapsHeadAndTail()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 1, 1, "RRU"));
            Assert.That(LevelEditing.Reverse(d, "a1"));
            Assert.That((Only(d).x, Only(d).y, Only(d).path), Is.EqualTo((3, 2, "DLL")));
            Assert.That(LevelEditing.Cells(Only(d)), Is.EquivalentTo(C((1, 1), (2, 1), (3, 1), (3, 2))));
        }

        [Test]
        public void ExtendAndShrink_Head()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 0, 0, "R"));
            Assert.That(LevelEditing.ExtendHead(d, "a1", Dir.Up));
            Assert.That(Only(d).path, Is.EqualTo("RU"), "head direction follows the new cell");
            Assert.That(LevelEditing.ExtendHead(d, "a1", Dir.Down), Is.False, "back onto its own cell");

            Assert.That(LevelEditing.ShrinkHead(d, "a1"));
            Assert.That(Only(d).path, Is.EqualTo("R"));
            Assert.That(LevelEditing.ShrinkHead(d, "a1"), Is.False, "an arrow must keep at least 2 cells");
        }

        [Test]
        public void ExtendAndShrink_Tail()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 1, 1, "R"));
            Assert.That(LevelEditing.ExtendTail(d, "a1", Dir.Down));
            Assert.That((Only(d).x, Only(d).y, Only(d).path), Is.EqualTo((1, 0, "UR")));
            Assert.That(LevelEditing.ExtendTail(d, "a1", Dir.Down), Is.False, "off the board");

            Assert.That(LevelEditing.ShrinkTail(d, "a1"));
            Assert.That((Only(d).x, Only(d).y, Only(d).path), Is.EqualTo((1, 1, "R")));
            Assert.That(LevelEditing.ShrinkTail(d, "a1"), Is.False);
        }

        [Test]
        public void Resize_ReportsThenDropsArrowsOutside()
        {
            LevelData d = Make.Level(6, 6, Make.Arrow("a1", 0, 0, "R"), Make.Arrow("a2", 4, 4, "R"));
            Assert.That(LevelEditing.OutsideAfterResize(d, 4, 4), Is.EqualTo(new[] { "a2" }));
            Assert.That(d.arrows, Has.Length.EqualTo(2), "only asks, does not remove yet");

            Assert.That(LevelEditing.Resize(d, 4, 4), Is.EqualTo(new[] { "a2" }));
            Assert.That((d.width, d.height, d.arrows.Length), Is.EqualTo((4, 4, 1)));
        }

        [Test]
        public void PickColor_AvoidsNeighbours_ThenLeastUsed()
        {
            LevelData d = Make.Level(6, 6, Make.Arrow("a1", 0, 0, "R"), Make.Arrow("a2", 0, 5, "R"));
            d.arrows[0].color = "blue";
            d.arrows[1].color = "red";

            Assert.That(LevelEditing.PickColor(d, C((0, 1), (1, 1)), Palette), Is.EqualTo("green"),
                "next to a1 so blue is out; red is used, green is not");
            Assert.That(LevelEditing.PickColor(d, C((0, 4), (1, 4)), new[] { "red", "blue" }), Is.EqualTo("blue"),
                "next to a2 so red is out despite equal use");
            Assert.That(LevelEditing.PickColor(d, C((3, 3), (4, 3)), Palette), Is.EqualTo("green"), "no neighbors takes the least used color");
        }

        [Test]
        public void Sketch_FollowsMouse_FillsJumps_AndBacktracks()
        {
            LevelData d = Make.Level(6, 6, Make.Arrow("a1", 3, 0, "U"));
            var sketch = C((0, 0));

            LevelEditing.ExtendSketch(d, sketch, new Cell(2, 0));
            Assert.That(sketch, Is.EqualTo(C((0, 0), (1, 0), (2, 0))), "mouse jumping 2 cells fills the one in between");

            LevelEditing.ExtendSketch(d, sketch, new Cell(5, 0));
            Assert.That(sketch, Is.EqualTo(C((0, 0), (1, 0), (2, 0))), "stops before a1");

            LevelEditing.ExtendSketch(d, sketch, new Cell(2, 2));
            Assert.That(sketch.Last(), Is.EqualTo(new Cell(2, 2)));

            LevelEditing.ExtendSketch(d, sketch, new Cell(1, 0));
            Assert.That(sketch, Is.EqualTo(C((0, 0), (1, 0))), "dragging back removes the cells just drawn");
        }

        [Test]
        public void DragEnd_ExtendsIntoFreeCells_AndShrinksBackIntoBody()
        {
            LevelData d = Make.Level(6, 6, Make.Arrow("a1", 0, 0, "R"), Make.Arrow("a2", 4, 3, "U"));

            Assert.That(LevelEditing.DragEnd(d, "a1", true, new Cell(1, 3)));
            Assert.That(Only2(d).path, Is.EqualTo("RUUU"));

            Assert.That(LevelEditing.DragEnd(d, "a1", true, new Cell(1, 1)));
            Assert.That(Only2(d).path, Is.EqualTo("RU"));

            Assert.That(LevelEditing.DragEnd(d, "a1", true, new Cell(0, 0)));
            Assert.That(Only2(d).path, Is.EqualTo("R"), "no shorter than 2 cells");

            Assert.That(LevelEditing.DragEnd(d, "a1", false, new Cell(0, 2)));
            Assert.That((Only2(d).x, Only2(d).y, Only2(d).path), Is.EqualTo((0, 2, "DDR")), "tail dragged up");
        }

        static ArrowData Only2(LevelData d) => d.arrows.First(a => a.id == "a1");

        [Test]
        public void DragMove_SlidesAroundObstacles()
        {
            LevelData d = Make.Level(6, 6, Make.Arrow("a1", 0, 0, "R"), Make.Arrow("a2", 3, 0, "U"));
            Cell anchor = LevelEditing.DragMove(d, "a1", new Cell(0, 0), new Cell(3, 2));
            Assert.That(anchor, Is.EqualTo(new Cell(3, 2)), "blocked by a2 horizontally, so goes up then across");
            Assert.That((Only2(d).x, Only2(d).y), Is.EqualTo((3, 2)));

            anchor = LevelEditing.DragMove(d, "a1", anchor, new Cell(9, 2));
            Assert.That(anchor, Is.EqualTo(new Cell(4, 2)), "stops at the board edge");
        }

        [Test]
        public void RenameAndSetPath_RefuseBadInput()
        {
            LevelData d = Make.Level(5, 5, Make.Arrow("a1", 0, 0, "R"), Make.Arrow("a2", 0, 2, "R"));
            Assert.That(LevelEditing.Rename(d, "a1", "a2"), Is.False, "duplicate id");
            Assert.That(LevelEditing.Rename(d, "a1", " "), Is.False);
            Assert.That(LevelEditing.Rename(d, "a1", "dau"));
            Assert.That(d.arrows[0].id, Is.EqualTo("dau"));

            Assert.That(LevelEditing.SetPath(d, "dau", "u"));
            Assert.That(d.arrows[0].path, Is.EqualTo("U"), "lowercase is converted to uppercase");
            Assert.That(LevelEditing.SetPath(d, "dau", "UU"), Is.False, "overlaps a2");
            Assert.That(LevelEditing.SetPath(d, "dau", "RL"), Is.False, "overlaps itself");
            Assert.That(LevelEditing.SetPath(d, "dau", "X"), Is.False);
            Assert.That(d.arrows[0].path, Is.EqualTo("U"));
        }

        [Test]
        public void EditedLevel_StillValidates()
        {
            // Draw, reverse, extend, move: the result is still normal level data the validator can read.
            LevelData d = Make.Level(6, 6);
            LevelEditing.Add(d, C((0, 0), (1, 0), (1, 1)), "blue");
            LevelEditing.Add(d, C((3, 3), (4, 3)), "red");
            LevelEditing.Reverse(d, "a2");
            LevelEditing.ExtendHead(d, "a1", Dir.Up);
            LevelEditing.Move(d, "a2", Dir.Down);

            LevelReport r = LevelValidator.Validate(d);
            Assert.That(r.Errors, Is.Empty);
            Assert.That(r.ArrowCount, Is.EqualTo(2));
        }
    }
}
