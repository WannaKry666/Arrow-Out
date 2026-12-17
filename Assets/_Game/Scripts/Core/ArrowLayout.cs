using System;
using System.Collections.Generic;
using System.Linq;

namespace ArrowOut.Core
{
    /// <summary>Look of a layout: how many arrows are long and how many sit inside the bend of another arrow.</summary>
    public readonly struct LayoutLook
    {
        public readonly int Count, Long, Wrapped;

        public LayoutLook(int count, int @long, int wrapped)
        {
            Count = count;
            Long = @long;
            Wrapped = wrapped;
        }

        public float LongShare => Count == 0 ? 0 : (float)Long / Count;
        public float WrapShare => Count == 0 ? 0 : (float)Wrapped / Count;
    }

    /// <summary>
    /// Measures for the "long arrows that wrap around others" design rule.
    /// An arrow is long when it has at least <see cref="LongLength"/> cells, which grows with the board.
    /// Arrow B is wrapped when one of its cells sees the same other arrow A in at least 3 of the 4 directions
    /// within <see cref="Reach"/> cells: B sits inside a U, C or spiral made by A.
    /// </summary>
    public static class ArrowLayout
    {
        /// <summary>Cells an arrow needs to count as long: half the short side of the board, at least 4.</summary>
        public static int LongLength(int width, int height) => Math.Max(4, (Math.Min(width, height) + 1) / 2);

        /// <summary>How far a cell looks for the arrow around it: half the short side of the board, at least 3.</summary>
        public static int Reach(int width, int height) => Math.Max(3, Math.Min(width, height) / 2);

        public static LayoutLook Measure(LevelData d)
        {
            List<List<Cell>> arrows = (d.arrows ?? Array.Empty<ArrowData>()).Select(LevelEditing.Cells).Where(c => c != null).ToList();
            var owner = new int[d.width * d.height];
            for (int i = 0; i < owner.Length; i++) owner[i] = -1;
            for (int i = 0; i < arrows.Count; i++)
                foreach (Cell c in arrows[i])
                    if (c.X >= 0 && c.Y >= 0 && c.X < d.width && c.Y < d.height) owner[c.Y * d.width + c.X] = i;
            return Measure(d.width, d.height, owner, arrows);
        }

        /// <param name="owner">Index of the arrow on each cell (row by row from the bottom), -1 for none.</param>
        /// <param name="arrows">Cells of each arrow, in the same order as the indexes in <paramref name="owner"/>.</param>
        public static LayoutLook Measure(int width, int height, int[] owner, IReadOnlyList<IReadOnlyList<Cell>> arrows)
        {
            int longLength = LongLength(width, height);
            int count = arrows.Count;
            int @long = arrows.Count(a => a.Count >= longLength);
            int wrapped = 0;
            for (int i = 0; i < count; i++)
                if (IsWrapped(width, height, owner, arrows, i)) wrapped++;
            return new LayoutLook(count, @long, wrapped);
        }

        static bool IsWrapped(int width, int height, int[] owner, IReadOnlyList<IReadOnlyList<Cell>> arrows, int self)
        {
            int reach = Reach(width, height);
            var seen = new Dictionary<int, int>(); // other arrow -> bit mask of directions it was seen in
            foreach (Cell start in arrows[self])
            {
                seen.Clear();
                for (int d = 0; d < 4; d++)
                {
                    Cell c = start;
                    for (int k = 0; k < reach; k++)
                    {
                        c = c.Step((Dir)d);
                        if (c.X < 0 || c.Y < 0 || c.X >= width || c.Y >= height) break;
                        int o = owner[c.Y * width + c.X];
                        if (o < 0 || o == self) continue;
                        seen.TryGetValue(o, out int mask);
                        seen[o] = mask | (1 << d);
                    }
                }
                foreach (int mask in seen.Values)
                    if (Bits(mask) >= 3) return true;
            }
            return false;
        }

        static int Bits(int mask)
        {
            int n = 0;
            for (; mask != 0; mask &= mask - 1) n++;
            return n;
        }
    }
}
