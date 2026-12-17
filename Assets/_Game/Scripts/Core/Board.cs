using System.Collections.Generic;

namespace ArrowOut.Core
{
    /// <summary>Board state: which arrows remain and which cells are occupied. Built by <see cref="LevelValidator"/>.</summary>
    public sealed class Board
    {
        readonly Dictionary<Cell, Arrow> occupied = new Dictionary<Cell, Arrow>();
        readonly List<Arrow> remaining;

        internal Board(BoardShape shape, List<Arrow> arrows)
        {
            Shape = shape;
            Width = shape.Width;
            Height = shape.Height;
            remaining = new List<Arrow>(arrows);
            foreach (Arrow a in arrows)
                foreach (Cell c in a.Body)
                    occupied[c] = a;
        }

        public int Width { get; }
        public int Height { get; }

        /// <summary>Which cells belong to the board; cells outside the shape are empty space arrows can fly through.</summary>
        public BoardShape Shape { get; }
        public IReadOnlyList<Arrow> Remaining => remaining;

        public int ArrowsLeft => remaining.Count;

        public Arrow ArrowAt(Cell c) => occupied.TryGetValue(c, out Arrow a) ? a : null;

        /// <summary>How many cells the arrow head can travel before hitting another arrow; equals Route.Count if it can escape.</summary>
        public int FreeSteps(Arrow arrow)
        {
            IReadOnlyList<Cell> cells = arrow.Route;
            for (int i = 0; i < cells.Count; i++)
                if (occupied.ContainsKey(cells[i])) return i;
            return cells.Count;
        }

        public bool CanEscape(Arrow arrow) => FreeSteps(arrow) == arrow.Route.Count;

        internal void Remove(Arrow arrow)
        {
            remaining.Remove(arrow);
            foreach (Cell c in arrow.Body) occupied.Remove(c);
        }
    }
}
