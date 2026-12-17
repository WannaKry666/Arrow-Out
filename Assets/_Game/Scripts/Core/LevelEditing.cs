using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ArrowOut.Core
{
    /// <summary>
    /// Level editing operations for the level editor. Every method changes <see cref="LevelData"/> directly and returns false if
    /// it cannot (cell already taken, off the board, arrow too short); the data is then left unchanged.
    /// Unplayable layouts such as an arrow blocking itself or arrows blocking each other in a loop are not prevented:
    /// <see cref="LevelValidator"/> reports those.
    /// </summary>
    public static class LevelEditing
    {
        /// <summary>The arrow's cells from tail to head; null if the path is broken.</summary>
        public static List<Cell> Cells(ArrowData a)
        {
            if (a == null || !PathText.TryParse(a.path, out List<Dir> steps) || steps.Count == 0) return null;
            return PathText.Walk(new Cell(a.x, a.y), steps);
        }

        /// <summary>A board cell: inside the frame and inside the board shape.</summary>
        public static bool Inside(LevelData d, Cell c) => BoardShape.Contains(d, c);

        public static ArrowData ArrowAt(LevelData d, Cell c) =>
            Arrows(d).FirstOrDefault(a => Cells(a)?.Contains(c) == true);

        /// <summary>A board cell with no arrow on it, ignoring <paramref name="ignore"/>.</summary>
        public static bool IsFree(LevelData d, Cell c, ArrowData ignore = null)
        {
            if (!Inside(d, c)) return false;
            foreach (ArrowData a in Arrows(d))
                if (a != ignore && Cells(a)?.Contains(c) == true) return false;
            return true;
        }

        /// <summary>Next id of the form a1, a2...: one above the largest number in use.</summary>
        public static string NextId(LevelData d)
        {
            int max = 0;
            foreach (ArrowData a in Arrows(d))
                if (a.id != null && a.id.Length > 1 && a.id[0] == 'a' && int.TryParse(a.id.Substring(1), out int n) && n > max)
                    max = n;
            return "a" + (max + 1);
        }

        /// <summary>Turns a chain of adjacent cells into a path; null if fewer than 2 cells or two cells are not adjacent.</summary>
        public static string PathFromCells(IReadOnlyList<Cell> cells)
        {
            if (cells == null || cells.Count < 2) return null;
            var sb = new StringBuilder(cells.Count - 1);
            for (int i = 1; i < cells.Count; i++)
            {
                if (!TryStep(cells[i - 1], cells[i], out Dir dir)) return null;
                sb.Append(Letter(dir));
            }
            return sb.ToString();
        }

        /// <summary>Adds an arrow through the given cells (tail first, head last). Returns the new arrow, or null.</summary>
        public static ArrowData Add(LevelData d, IReadOnlyList<Cell> cells, string color)
        {
            string path = PathFromCells(cells);
            if (path == null) return null;
            if (cells.Distinct().Count() != cells.Count) return null;
            if (!cells.All(c => IsFree(d, c))) return null;

            var arrow = new ArrowData { id = NextId(d), x = cells[0].X, y = cells[0].Y, path = path, color = color };
            d.arrows = Arrows(d).Append(arrow).ToArray();
            return arrow;
        }

        public static bool Remove(LevelData d, string id)
        {
            ArrowData a = Find(d, id);
            if (a == null) return false;
            d.arrows = Arrows(d).Where(x => x != a).ToArray();
            return true;
        }

        /// <summary>Moves the whole arrow one cell.</summary>
        public static bool Move(LevelData d, string id, Dir dir)
        {
            ArrowData a = Find(d, id);
            List<Cell> cells = Cells(a);
            if (cells == null || !cells.All(c => IsFree(d, c.Step(dir), a))) return false;
            Cell tail = cells[0].Step(dir);
            a.x = tail.X;
            a.y = tail.Y;
            return true;
        }

        /// <summary>Swaps head and tail.</summary>
        public static bool Reverse(LevelData d, string id)
        {
            ArrowData a = Find(d, id);
            List<Cell> cells = Cells(a);
            if (cells == null) return false;
            cells.Reverse();
            a.x = cells[0].X;
            a.y = cells[0].Y;
            a.path = PathFromCells(cells);
            return true;
        }

        /// <summary>Adds one cell in front of the head in the given direction; the head direction follows.</summary>
        public static bool ExtendHead(LevelData d, string id, Dir dir)
        {
            ArrowData a = Find(d, id);
            List<Cell> cells = Cells(a);
            if (cells == null || !IsFree(d, cells[cells.Count - 1].Step(dir))) return false;
            a.path += Letter(dir);
            return true;
        }

        /// <summary>Adds one cell behind the tail in the given direction (from the current tail).</summary>
        public static bool ExtendTail(LevelData d, string id, Dir dir)
        {
            ArrowData a = Find(d, id);
            List<Cell> cells = Cells(a);
            if (cells == null) return false;
            Cell tail = cells[0].Step(dir);
            if (!IsFree(d, tail)) return false;
            a.x = tail.X;
            a.y = tail.Y;
            a.path = Letter(Opposite(dir)) + a.path;
            return true;
        }

        /// <summary>Removes the head cell. The arrow must keep at least 2 cells.</summary>
        public static bool ShrinkHead(LevelData d, string id)
        {
            ArrowData a = Find(d, id);
            if (Cells(a) == null || a.path.Length < 2) return false;
            a.path = a.path.Substring(0, a.path.Length - 1);
            return true;
        }

        /// <summary>Removes the tail cell. The arrow must keep at least 2 cells.</summary>
        public static bool ShrinkTail(LevelData d, string id)
        {
            ArrowData a = Find(d, id);
            List<Cell> cells = Cells(a);
            if (cells == null || a.path.Length < 2) return false;
            a.x = cells[1].X;
            a.y = cells[1].Y;
            a.path = a.path.Substring(1);
            return true;
        }

        /// <summary>Renames the arrow. Empty ids and ids used by another arrow are rejected.</summary>
        public static bool Rename(LevelData d, string id, string newId)
        {
            ArrowData a = Find(d, id);
            if (a == null || string.IsNullOrWhiteSpace(newId)) return false;
            newId = newId.Trim();
            if (newId != id && Find(d, newId) != null) return false;
            a.id = newId;
            return true;
        }

        /// <summary>Sets a new path, keeping the tail cell. Rejects broken paths, overlaps, self-overlaps and leaving the board.</summary>
        public static bool SetPath(LevelData d, string id, string path)
        {
            ArrowData a = Find(d, id);
            if (a == null) return false;
            path = (path ?? "").Trim().ToUpperInvariant();
            List<Cell> cells = Cells(new ArrowData { x = a.x, y = a.y, path = path });
            if (cells == null || cells.Distinct().Count() != cells.Count || !cells.All(c => IsFree(d, c, a))) return false;
            a.path = path;
            return true;
        }

        /// <summary>Ids of arrows that would fall off if the board were resized; the tool uses this to ask first.</summary>
        public static List<string> OutsideAfterResize(LevelData d, int width, int height) =>
            Arrows(d).Where(a => Cells(a)?.Any(c => c.X >= width || c.Y >= height) ?? false).Select(a => a.id).ToList();

        /// <summary>Resizes the board, dropping arrows that fall off. Returns the ids of the dropped arrows.</summary>
        public static List<string> Resize(LevelData d, int width, int height)
        {
            List<string> removed = OutsideAfterResize(d, width, height);
            d.arrows = Arrows(d).Where(a => !removed.Contains(a.id)).ToArray();
            BoardShape shape = BoardShape.Of(d).Resized(width, height);
            d.width = width;
            d.height = height;
            d.mask = shape.ToMask();
            return removed;
        }

        // ---------- Board shape ----------

        /// <summary>Ids of arrows with cells outside the given shape; the tool uses this to ask before changing the shape.</summary>
        public static List<string> OutsideShape(LevelData d, BoardShape shape) =>
            Arrows(d).Where(a => Cells(a)?.Any(c => !shape.Contains(c)) ?? false).Select(a => a.id).ToList();

        /// <summary>Changes the board shape (same frame), dropping arrows outside the new shape. Returns the ids of the dropped arrows.</summary>
        public static List<string> SetShape(LevelData d, BoardShape shape)
        {
            if (shape.Width != d.width || shape.Height != d.height)
                throw new System.ArgumentException($"Hình {shape.Width}x{shape.Height} khác khung bảng {d.width}x{d.height}.");
            List<string> removed = OutsideShape(d, shape);
            d.arrows = Arrows(d).Where(a => !removed.Contains(a.id)).ToArray();
            d.mask = shape.ToMask();
            return removed;
        }

        /// <summary>
        /// Adds a cell to the shape or removes one from it. Cells holding an arrow and the last remaining cell cannot be removed.
        /// Returns true if the shape changed.
        /// </summary>
        public static bool PaintCell(LevelData d, Cell c, bool inside)
        {
            if (c.X < 0 || c.Y < 0 || c.X >= d.width || c.Y >= d.height) return false;
            if (BoardShape.Contains(d, c) == inside) return false;
            if (!inside && ArrowAt(d, c) != null) return false;
            BoardShape shape = BoardShape.Of(d).With(c, inside);
            if (shape.Count == 0) return false;
            d.mask = shape.ToMask();
            return true;
        }

        /// <summary>
        /// Picks a color for an arrow through the given cells: avoids colors of adjacent arrows, then among the rest
        /// takes the least used, ties broken by list order. <paramref name="self"/> does not count as a neighbor.
        /// </summary>
        public static string PickColor(LevelData d, IReadOnlyList<Cell> cells, IReadOnlyList<string> palette, ArrowData self = null)
        {
            if (palette == null || palette.Count == 0) return "";
            var near = new HashSet<string>();
            foreach (Cell c in cells)
                foreach (Dir dir in AllDirs)
                {
                    ArrowData other = ArrowAt(d, c.Step(dir));
                    if (other != null && other != self && other.color != null) near.Add(other.color);
                }

            IEnumerable<string> pool = palette.Where(p => !near.Contains(p));
            if (!pool.Any()) pool = palette;
            return pool.OrderBy(p => Arrows(d).Count(a => a != self && a.color == p)).First();
        }

        // ---------- Mouse dragging ----------
        // A fast drag can skip several cells at once, so the methods below walk one cell at a time toward the target
        // and stop at the last valid cell.

        /// <summary>
        /// The stroke being drawn: walks from the last cell toward <paramref name="target"/>, adding each empty cell; stepping back onto the previous cell removes the last one.
        /// Stops at a cell with an arrow, a cell off the board, or a cell already in the stroke.
        /// </summary>
        public static void ExtendSketch(LevelData d, List<Cell> sketch, Cell target)
        {
            // Mouse went back to a drawn cell: cut the stroke back to that cell.
            int back = sketch.IndexOf(target);
            if (back >= 0)
            {
                sketch.RemoveRange(back + 1, sketch.Count - back - 1);
                return;
            }
            for (int guard = 0; sketch.Count > 0 && guard < 400; guard++)
            {
                Cell last = sketch[sketch.Count - 1];
                if (!(Toward(last, target) is Dir dir)) return;
                Cell next = last.Step(dir);
                if (sketch.Count >= 2 && next.Equals(sketch[sketch.Count - 2]))
                    sketch.RemoveAt(sketch.Count - 1);
                else if (IsFree(d, next) && !sketch.Contains(next))
                    sketch.Add(next);
                else
                    return;
            }
        }

        /// <summary>
        /// Drags the head (or tail) of an arrow toward the target cell: into empty cells it extends, back into the body it shortens.
        /// Returns true if the arrow changed.
        /// </summary>
        public static bool DragEnd(LevelData d, string id, bool head, Cell target)
        {
            bool changed = false;

            // Mouse moved back into the body: shorten to that cell (the arrow keeps at least 2 cells).
            List<Cell> body = Cells(Find(d, id));
            if (body != null && body.Contains(target))
            {
                while (true)
                {
                    body = Cells(Find(d, id));
                    Cell end = head ? body[body.Count - 1] : body[0];
                    if (end.Equals(target) || !(head ? ShrinkHead(d, id) : ShrinkTail(d, id))) return changed;
                    changed = true;
                }
            }

            for (int guard = 0; guard < 400; guard++)
            {
                List<Cell> cells = Cells(Find(d, id));
                if (cells == null) return changed;
                if (!head) cells.Reverse();
                Cell end = cells[cells.Count - 1];
                if (!(Toward(end, target) is Dir dir)) return changed;

                bool ok = end.Step(dir).Equals(cells[cells.Count - 2])
                    ? head ? ShrinkHead(d, id) : ShrinkTail(d, id)
                    : head ? ExtendHead(d, id, dir) : ExtendTail(d, id, dir);
                if (!ok) return changed;
                changed = true;
            }
            return changed;
        }

        /// <summary>
        /// Moves the whole arrow with the mouse: <paramref name="anchor"/> is the held cell, walking one cell at a time toward <paramref name="target"/>.
        /// Returns the new held cell (the last cell it could move to).
        /// </summary>
        public static Cell DragMove(LevelData d, string id, Cell anchor, Cell target)
        {
            for (int guard = 0; guard < 400; guard++)
            {
                if (!(Toward(anchor, target) is Dir dir)) break;
                if (!Move(d, id, dir))
                {
                    // Blocked on this axis, try the other so a diagonal drag still slides along the obstacle.
                    if (!(TowardOther(anchor, target, dir) is Dir other) || !Move(d, id, other)) break;
                    dir = other;
                }
                anchor = anchor.Step(dir);
            }
            return anchor;
        }

        /// <summary>One step direction from one cell toward another, favoring the longer axis; null if already there.</summary>
        public static Dir? Toward(Cell from, Cell to)
        {
            int dx = to.X - from.X, dy = to.Y - from.Y;
            if (dx == 0 && dy == 0) return null;
            if (System.Math.Abs(dx) >= System.Math.Abs(dy)) return dx > 0 ? Dir.Right : Dir.Left;
            return dy > 0 ? Dir.Up : Dir.Down;
        }

        static Dir? TowardOther(Cell from, Cell to, Dir tried)
        {
            bool triedX = tried == Dir.Left || tried == Dir.Right;
            int dx = to.X - from.X, dy = to.Y - from.Y;
            if (triedX && dy != 0) return dy > 0 ? Dir.Up : Dir.Down;
            if (!triedX && dx != 0) return dx > 0 ? Dir.Right : Dir.Left;
            return null;
        }

        public static readonly Dir[] AllDirs = { Dir.Up, Dir.Right, Dir.Down, Dir.Left };

        public static Dir Opposite(Dir d) => (Dir)(((int)d + 2) % 4);

        public static char Letter(Dir d) => "URDL"[(int)d];

        static bool TryStep(Cell from, Cell to, out Dir dir)
        {
            foreach (Dir d in AllDirs)
                if (from.Step(d).Equals(to)) { dir = d; return true; }
            dir = Dir.Up;
            return false;
        }

        static ArrowData Find(LevelData d, string id) => Arrows(d).FirstOrDefault(a => a.id == id);

        static ArrowData[] Arrows(LevelData d) => d.arrows ?? (d.arrows = new ArrowData[0]);
    }
}
