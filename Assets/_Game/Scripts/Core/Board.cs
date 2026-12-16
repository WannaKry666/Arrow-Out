using System.Collections.Generic;
using System.Linq;

namespace ArrowOut.Core
{
    /// <summary>Trạng thái bảng: mũi tên nào còn lại và ô nào bị chiếm. Tạo bằng <see cref="LevelValidator"/>.</summary>
    public sealed class Board
    {
        readonly Dictionary<Cell, Arrow> occupied = new Dictionary<Cell, Arrow>();
        readonly List<ArrowGroup> remaining;

        internal Board(int width, int height, List<ArrowGroup> groups, List<Corner> corners, List<Pipe> pipes)
        {
            Width = width;
            Height = height;
            Corners = corners;
            Pipes = pipes;
            remaining = new List<ArrowGroup>(groups);
            foreach (ArrowGroup g in groups)
                foreach (Arrow a in g.Arrows)
                    foreach (Cell c in a.Body)
                        occupied[c] = a;
        }

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<Corner> Corners { get; }
        public IReadOnlyList<Pipe> Pipes { get; }
        public IReadOnlyList<ArrowGroup> Remaining => remaining;

        public int ArrowsLeft => remaining.Sum(g => g.Arrows.Count);

        public Arrow ArrowAt(Cell c) => occupied.TryGetValue(c, out Arrow a) ? a : null;

        /// <summary>Số ô đầu mũi tên đi được trước khi vướng mũi tên khác; bằng Route.Cells.Count nếu thoát được.</summary>
        public int FreeSteps(Arrow arrow)
        {
            IReadOnlyList<Cell> cells = arrow.Route.Cells;
            for (int i = 0; i < cells.Count; i++)
                if (occupied.ContainsKey(cells[i])) return i;
            return cells.Count;
        }

        public bool CanEscape(Arrow arrow) =>
            arrow.Route.End == RouteEnd.Exit && FreeSteps(arrow) == arrow.Route.Cells.Count;

        public bool CanEscape(ArrowGroup group) => group.Arrows.All(CanEscape);

        internal void Remove(ArrowGroup group)
        {
            remaining.Remove(group);
            foreach (Arrow a in group.Arrows)
                foreach (Cell c in a.Body)
                    occupied.Remove(c);
        }
    }
}
