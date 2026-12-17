using System;
using System.Collections.Generic;

namespace ArrowOut.Core
{
    public enum Dir { Up, Right, Down, Left }

    /// <summary>A board cell. (0,0) is the bottom-left corner.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y) { X = x; Y = y; }

        public Cell Step(Dir d)
        {
            switch (d)
            {
                case Dir.Up: return new Cell(X, Y + 1);
                case Dir.Down: return new Cell(X, Y - 1);
                case Dir.Left: return new Cell(X - 1, Y);
                default: return new Cell(X + 1, Y);
            }
        }

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => X * 397 ^ Y;
        public override string ToString() => $"({X},{Y})";
    }

    public static class PathText
    {
        /// <summary>Parses a string like "RRU" into directions. Returns false on an unknown character.</summary>
        public static bool TryParse(string text, out List<Dir> dirs)
        {
            dirs = new List<Dir>();
            if (text == null) return false;
            foreach (char c in text)
            {
                switch (c)
                {
                    case 'U': dirs.Add(Dir.Up); break;
                    case 'R': dirs.Add(Dir.Right); break;
                    case 'D': dirs.Add(Dir.Down); break;
                    case 'L': dirs.Add(Dir.Left); break;
                    default: return false;
                }
            }
            return true;
        }

        public static List<Cell> Walk(Cell start, List<Dir> dirs)
        {
            var cells = new List<Cell>(dirs.Count + 1) { start };
            foreach (Dir d in dirs) cells.Add(cells[cells.Count - 1].Step(d));
            return cells;
        }
    }
}
