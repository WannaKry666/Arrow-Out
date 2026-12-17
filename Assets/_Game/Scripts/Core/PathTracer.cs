using System.Collections.Generic;
using System.Linq;

namespace ArrowOut.Core
{
    public static class PathTracer
    {
        /// <summary>
        /// The cells from just ahead of the arrow head straight to the board edge, ignoring other arrows.
        /// Null if its own body is in the way.
        /// </summary>
        public static IReadOnlyList<Cell> Trace(int width, int height, IReadOnlyList<Cell> body, Dir dir)
        {
            var cells = new List<Cell>();
            Cell at = body[body.Count - 1].Step(dir);
            while (at.X >= 0 && at.Y >= 0 && at.X < width && at.Y < height)
            {
                // The starting body always counts as an obstacle, even the part of the tail that has already moved away:
                // the player can tell at a glance without counting lengths.
                if (body.Contains(at)) return null;
                cells.Add(at);
                at = at.Step(dir);
            }
            return cells;
        }
    }
}
