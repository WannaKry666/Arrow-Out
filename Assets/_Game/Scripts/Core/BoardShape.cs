using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ArrowOut.Core
{
    /// <summary>Board shape presets available in the level editor.</summary>
    public enum ShapeKind { Rectangle, Heart, Diamond, Circle, Star, Hexagon, Cross, Triangle, Ring }

    /// <summary>
    /// Which cells belong to the board. The board still has a width x height rectangular frame; the shape only decides which cells can hold arrows.
    /// Cells outside the shape are empty space: arrows fly through them and escape when they leave the frame, like on a rectangular board.
    /// In a level file the shape is stored as the "mask" field: one string per row from top to bottom, '#' is a board cell, '.' is empty.
    /// No "mask" means a full rectangular board.
    /// </summary>
    public sealed class BoardShape
    {
        public const char In = '#', Out = '.';

        public static readonly string[] KindNames =
            { "Rectangle", "Heart", "Diamond", "Circle", "Star", "Hexagon", "Cross", "Triangle", "Ring" };

        readonly bool[] cells;

        public int Width { get; }
        public int Height { get; }

        /// <summary>Number of board cells.</summary>
        public int Count { get; }

        public bool IsFull => Count == Width * Height;

        BoardShape(int width, int height, bool[] cells)
        {
            Width = width;
            Height = height;
            this.cells = cells;
            Count = cells.Count(c => c);
        }

        public static BoardShape Full(int width, int height) =>
            new BoardShape(width, height, Enumerable.Repeat(true, Math.Max(0, width * height)).ToArray());

        /// <summary>The level's shape. Broken mask parts count as board cells; <see cref="LevelValidator"/> reports the error.</summary>
        public static BoardShape Of(LevelData d) => FromMask(d.mask, d.width, d.height);

        public static BoardShape FromMask(string[] mask, int width, int height)
        {
            width = Math.Max(0, width);
            height = Math.Max(0, height);
            var cells = new bool[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    cells[y * width + x] = MaskSays(mask, height, x, y);
            return new BoardShape(width, height, cells);
        }

        /// <summary>Whether a cell belongs to the board, read straight from the level mask without building the whole shape.</summary>
        public static bool Contains(LevelData d, Cell c) =>
            c.X >= 0 && c.Y >= 0 && c.X < d.width && c.Y < d.height && MaskSays(d.mask, d.height, c.X, c.Y);

        static bool MaskSays(string[] mask, int height, int x, int y)
        {
            if (mask == null || mask.Length == 0) return true;
            int row = height - 1 - y;
            if (row < 0 || row >= mask.Length || mask[row] == null || x >= mask[row].Length) return true;
            return mask[row][x] != Out;
        }

        public bool Contains(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height && cells[c.Y * Width + c.X];

        public IEnumerable<Cell> Cells()
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (cells[y * Width + x]) yield return new Cell(x, y);
        }

        /// <summary>A copy with one cell changed.</summary>
        public BoardShape With(Cell c, bool inside)
        {
            var copy = (bool[])cells.Clone();
            if (c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height) copy[c.Y * Width + c.X] = inside;
            return new BoardShape(Width, Height, copy);
        }

        /// <summary>Resizes the frame, keeping the bottom-left corner. Newly added cells are board cells.</summary>
        public BoardShape Resized(int width, int height)
        {
            var copy = new bool[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    copy[y * width + x] = x >= Width || y >= Height || cells[y * Width + x];
            return new BoardShape(width, height, copy);
        }

        /// <summary>Mask to write to the file; null for a full rectangular board.</summary>
        public string[] ToMask()
        {
            if (IsFull) return null;
            var rows = new string[Height];
            for (int row = 0; row < Height; row++)
            {
                var sb = new StringBuilder(Width);
                int y = Height - 1 - row;
                for (int x = 0; x < Width; x++) sb.Append(cells[y * Width + x] ? In : Out);
                rows[row] = sb.ToString();
            }
            return rows;
        }

        /// <summary>Problems with the mask in a level file; empty if usable.</summary>
        public static List<string> MaskProblems(LevelData d)
        {
            var p = new List<string>();
            if (d.mask == null || d.mask.Length == 0) return p;
            if (d.mask.Length != d.height)
                p.Add($"mask có {d.mask.Length} dòng, phải bằng chiều cao {d.height}.");
            for (int i = 0; i < d.mask.Length; i++)
            {
                string row = d.mask[i] ?? "";
                if (row.Length != d.width) p.Add($"mask dòng {i + 1} dài {row.Length} ký tự, phải bằng chiều rộng {d.width}.");
                if (row.Any(ch => ch != In && ch != Out)) p.Add($"mask dòng {i + 1} chỉ được gồm '{In}' và '{Out}'.");
            }
            if (p.Count == 0 && Of(d).Count == 0) p.Add("mask không có ô nào thuộc bảng.");
            return p;
        }

        // ---------- Shape presets ----------

        const int Samples = 4; // sample 4x4 points per cell; the cell is inside if more than half the points are

        /// <summary>A preset shape scaled to a width x height frame.</summary>
        public static BoardShape Preset(ShapeKind kind, int width, int height)
        {
            if (kind == ShapeKind.Rectangle) return Full(width, height);
            Func<double, double, bool> inside = Test(kind);
            // Straight-edged cross: sampling only the cell center keeps all arms equal, with no bulge at the junction.
            int samples = kind == ShapeKind.Cross ? 1 : Samples;
            var cells = new bool[Math.Max(0, width * height)];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < samples; sy++)
                        for (int sx = 0; sx < samples; sx++)
                        {
                            // Written as (2a - w) / w so mirrored cells give exactly opposite values and the shape does not skew from rounding.
                            double u = (2 * (x + (sx + 0.5) / samples) - width) / width;
                            double v = (2 * (y + (sy + 0.5) / samples) - height) / height;
                            if (inside(u, v)) hits++;
                        }
                    cells[y * width + x] = hits * 2 > samples * samples;
                }
            return new BoardShape(width, height, cells);
        }

        /// <summary>Tests whether point (u, v) is inside the shape; u, v range from -1 to 1, v points up.</summary>
        static Func<double, double, bool> Test(ShapeKind kind)
        {
            switch (kind)
            {
                case ShapeKind.Heart:
                    // The curve (x^2 + y^2 - 1)^3 = x^2 y^3 lies within x in [-1.14, 1.14], y in [-1, 1.24]; stretch it to fit the frame.
                    return (u, v) =>
                    {
                        double x = u * 1.14, y = v * 1.1 + 0.15; // heart tip sits slightly above the frame bottom so the last row is not empty
                        double a = x * x + y * y - 1;
                        return a * a * a - x * x * y * y * y <= 0;
                    };
                case ShapeKind.Diamond:
                    return (u, v) => Math.Abs(u) + Math.Abs(v) <= 1;
                case ShapeKind.Circle:
                    return (u, v) => u * u + v * v <= 1;
                case ShapeKind.Ring:
                    return (u, v) => { double r = u * u + v * v; return r <= 1 && r >= 0.42 * 0.42; };
                case ShapeKind.Star:
                    {
                        // 5-point star pointing up, inner radius larger than a regular star so small boards still get enough cells.
                        var points = new List<(double x, double y)>();
                        for (int i = 0; i < 10; i++)
                        {
                            double angle = Math.PI / 2 + i * Math.PI / 5;
                            double r = i % 2 == 0 ? 1 : 0.5;
                            points.Add((r * Math.Cos(angle), r * Math.Sin(angle)));
                        }
                        double minY = points.Min(p => p.y), maxX = points.Max(p => p.x);
                        // Shrink 10% so the sharp tips poke past the frame instead of losing the top and bottom rows.
                        return (u, v) => InPolygon(points, u * maxX * 0.9, (minY + (v + 1) / 2 * (1 - minY)) * 0.9);
                    }
                case ShapeKind.Hexagon:
                    return (u, v) => Math.Abs(u) <= 1 - 0.5 * Math.Abs(v);
                case ShapeKind.Cross:
                    return (u, v) => Math.Abs(u) <= 0.34 || Math.Abs(v) <= 0.34;
                case ShapeKind.Triangle:
                    return (u, v) => Math.Abs(u) <= (1.08 - v) / 2.08; // tip points up (slightly past the frame), base spans the full width
                default:
                    return (u, v) => true;
            }
        }

        static bool InPolygon(List<(double x, double y)> poly, double x, double y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                (double xi, double yi) = poly[i];
                (double xj, double yj) = poly[j];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }
    }
}
