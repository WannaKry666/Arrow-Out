using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace ArrowOut.Core
{
    /// <summary>One candidate made by the generator, with real metrics measured by <see cref="LevelValidator"/>.</summary>
    public sealed class GeneratedLevel
    {
        public LevelData Level { get; internal set; }
        public int ArrowCount { get; internal set; }
        public int Chain { get; internal set; }
        public int Free { get; internal set; }
        public float Fill { get; internal set; }

        /// <summary>Long and wrapped arrows, see <see cref="ArrowLayout"/>.</summary>
        public LayoutLook Look { get; internal set; }

        /// <summary>Distance from the target; 0 matches everything (arrow count, blocking chain, free at start, fill).</summary>
        public float Score { get; internal set; }
    }

    /// <summary>
    /// Generates solvable levels from settings. Approach: start from the locked arrows (or an empty board), then repeatedly add a
    /// random arrow, remove one, or replace one; keep only layouts that can be fully cleared, and accept new layouts by
    /// simulated annealing (usually accept better ones, sometimes worse ones to escape local minima). The best layout is kept.
    /// At 100% fill it works differently: split the whole board shape into arrows up front, then only use moves that keep it full
    /// (flip, move an end cell to a neighbor arrow, merge, split). During the search stuck layouts are allowed but heavily penalized,
    /// because a full board rarely clears completely from the first split.
    /// Design rule "long arrows that wrap around others": lengths lean toward long arrows (share longShare), and some arrows
    /// start as "frames" running along 3 or more sides of a rectangle, so other arrows end up inside their bend (share wrap).
    /// Both shares are also part of the score, so the search keeps them while making the level clearable.
    /// </summary>
    public static class LevelGenerator
    {
        /// <param name="locked">Arrows kept as-is; the generator fills in around them. Must be on the board and fully clearable.</param>
        /// <param name="palette">Color names to assign to new arrows; empty leaves the color blank.</param>
        /// <param name="progress">Called periodically with the fraction done (0-1); return false to stop early.</param>
        /// <returns>Candidates, best first. May be fewer than requested if stopped early.</returns>
        public static List<GeneratedLevel> Generate(GeneratorSettings s, IReadOnlyList<ArrowData> locked = null,
            IReadOnlyList<string> palette = null, Func<float, bool> progress = null)
        {
            List<string> problems = s.Problems();
            if (problems.Count > 0) throw new ArgumentException(string.Join(" ", problems));
            BoardShape shape = s.Shape();
            List<Piece> lockedPieces = ReadLocked(shape, locked);

            var results = new List<GeneratedLevel>();
            var seen = new HashSet<string>();
            Stopwatch clock = Stopwatch.StartNew();
            bool stop = false;

            for (int k = 0; k < s.candidates && !stop; k++)
            {
                var rng = new Random(unchecked(s.seed * 7919 + k * 104729));
                var search = new Search(s, shape, lockedPieces, rng);
                for (int it = 0; it < s.iterations; it++)
                {
                    search.Step(1f - (float)it / s.iterations);
                    if (search.BestScore <= 0) break;
                    if (it % 200 != 0) continue;
                    if (progress != null && !progress((k + (float)it / s.iterations) / s.candidates)) { stop = true; break; }
                    if (clock.Elapsed.TotalSeconds > s.timeLimitSeconds) { stop = true; break; }
                }

                GeneratedLevel g = Build(s, shape, search.Best, locked, palette);
                if (g != null && seen.Add(Signature(g.Level))) results.Add(g);
            }
            progress?.Invoke(1);
            return results.OrderBy(r => r.Score).ToList();
        }

        /// <summary>Distance from the target. Arrow count matters most, then blocking chain, free at start, fill, long and wrapped arrows.</summary>
        /// <param name="stuck">Number of arrows that cannot be cleared; only non-zero while searching for a full board.</param>
        /// <param name="missingBends">Total bends still missing versus minBends; only non-zero while searching for a full board.</param>
        internal static float Score(GeneratorSettings s, int boardCells, int count, int chain, int free, int cells, int duplicateShapes,
            LayoutLook look, int stuck = 0, int missingBends = 0)
        {
            float fill = (float)cells / boardCells;
            return 6f * stuck
                 + 1f * missingBends
                 + 3f * Math.Abs(count - s.arrowCount)
                 + 2f * Math.Abs(chain - s.chain)
                 + 1.5f * Math.Abs(free - s.free)
                 + Math.Max(0, Math.Abs(fill - s.fill) - 0.05f) * 10f // fill within 5% is ignored
                 + 0.25f * duplicateShapes
                 // Only falling short counts: more long or wrapped arrows than asked is fine.
                 + 1.5f * Math.Max(0, s.LongTarget - look.Long)
                 + 1.5f * Math.Max(0, (int)Math.Ceiling(s.wrap * s.arrowCount - 0.001f) - look.Wrapped);
        }

        // ---------- Layout during the search ----------

        sealed class Piece
        {
            public List<Cell> Cells;
            public Dir Head;
            public bool Locked;
            public ArrowData Source; // original locked arrow, to keep its id and color
            public string Path;
        }

        sealed class Search
        {
            readonly GeneratorSettings s;
            readonly Random rng;
            readonly int w, h;
            readonly BoardShape shape;
            readonly List<Cell> usable; // cells of the board shape, for picking random tail cells
            readonly int[] owner;
            readonly bool full; // 100% fill: the board is always full, see the LevelGenerator summary
            readonly bool measureLook; // long and wrapped arrows are only measured when the settings ask for them
            List<Piece> pieces;
            float score;

            public List<Piece> Best { get; private set; }
            public float BestScore { get; private set; } = float.MaxValue;

            public Search(GeneratorSettings s, BoardShape shape, List<Piece> locked, Random rng)
            {
                this.s = s;
                this.rng = rng;
                this.shape = shape;
                usable = shape.Cells().ToList();
                w = s.width;
                h = s.height;
                owner = new int[w * h];
                full = s.FillsBoard;
                measureLook = s.longShare > 0 || s.wrap > 0;
                pieces = new List<Piece>(locked);
                Rebuild();
                if (Evaluate(out int chain, out int free) > 0) throw new ArgumentException("Các mũi tên khóa chặn nhau, không gỡ được hết.");
                int stuck = 0;
                if (full)
                {
                    pieces.AddRange(Partition());
                    Rebuild();
                    stuck = Evaluate(out chain, out free);
                }
                score = Measure(chain, free, stuck);
                Best = new List<Piece>(pieces);
                BestScore = score;
            }

            /// <param name="heat">Falls from 1 toward 0: the hotter, the easier a worse layout is accepted.</param>
            public void Step(float heat)
            {
                List<Piece> before = new List<Piece>(pieces);
                if (!(full ? ProposeFull() : Propose())) return;

                int stuck = Evaluate(out int chain, out int free);
                if (stuck > 0 && !full)
                {
                    Restore(before);
                    return;
                }
                float next = Measure(chain, free, stuck);
                float temperature = 0.03f + 1.5f * heat;
                if (next <= score || rng.NextDouble() < Math.Exp((score - next) / temperature))
                {
                    score = next;
                    if (score < BestScore)
                    {
                        BestScore = score;
                        Best = new List<Piece>(pieces);
                    }
                }
                else Restore(before);
            }

            bool Propose()
            {
                int count = pieces.Count;
                bool canRemove = pieces.Any(p => !p.Locked);
                double r = rng.NextDouble();
                if (count < s.arrowCount && r < 0.6) return Add();
                if (count > s.arrowCount && r < 0.6 && canRemove) return RemoveRandom();

                r = rng.NextDouble();
                if (!canRemove || r < 0.35) return Add();
                if (r < 0.6) return RemoveRandom();
                RemoveRandom();
                return Add() || true; // replace: having removed one already counts as a change
            }

            bool Add()
            {
                Piece p = null;
                if (s.wrap > 0 && rng.NextDouble() < s.wrap)
                {
                    List<Cell> frame = FramePath(c => shape.Contains(c) && Owner(c) < 0);
                    if (frame != null) p = FromCells(frame);
                }
                p = p ?? RandomPiece();
                if (p == null) return false;
                pieces.Add(p);
                Claim(p, pieces.Count - 1);
                return true;
            }

            bool RemoveRandom()
            {
                List<int> free = Enumerable.Range(0, pieces.Count).Where(i => !pieces[i].Locked).ToList();
                if (free.Count == 0) return false;
                pieces.RemoveAt(free[rng.Next(free.Count)]);
                Rebuild();
                return true;
            }

            void Restore(List<Piece> before)
            {
                pieces = before;
                Rebuild();
            }

            float Measure(int chain, int free, int stuck)
            {
                int cells = pieces.Sum(p => p.Cells.Count);
                int duplicates = pieces.Count - pieces.Select(p => p.Path).Distinct().Count();
                // Normal search steps never create arrows missing bends; full-board steps can, so penalize them for the search to fix.
                int missingBends = full ? pieces.Sum(p => Math.Max(0, s.minBends - GeneratorSettings.Bends(p.Path))) : 0;
                LayoutLook look = measureLook ? ArrowLayout.Measure(w, h, owner, pieces.Select(p => (IReadOnlyList<Cell>)p.Cells).ToList()) : default;
                return Score(s, shape.Count, pieces.Count, chain, free, cells, duplicates, look, stuck, missingBends);
            }

            // ----- Long arrows and frames -----

            /// <summary>Random arrow length: long (from LongLength cells) with chance longShare, otherwise short.</summary>
            int PickLength()
            {
                int longMin = Math.Max(s.minLength, s.LongLength);
                int shortMax = Math.Min(s.maxLength, s.LongLength - 1);
                bool canLong = longMin <= s.maxLength, canShort = shortMax >= s.minLength;
                bool pickLong = canLong && (!canShort || rng.NextDouble() < s.longShare);
                return pickLong ? rng.Next(longMin, s.maxLength + 1) : rng.Next(s.minLength, shortMax + 1);
            }

            /// <summary>Number of frame arrows to place: about one frame for every two arrows that should be wrapped.</summary>
            int FrameCount => s.wrap <= 0 ? 0 : Math.Max(1, (int)Math.Round(s.arrowCount * s.wrap / 2));

            /// <summary>
            /// A "frame" arrow: cells along at least 3 sides of a random rectangle, all open, so the inside of the rectangle is
            /// wrapped by it. Ordered so the head points away from the arrow's own body; null if no frame fits.
            /// </summary>
            List<Cell> FramePath(Func<Cell, bool> isOpen)
            {
                int most = Math.Min(s.maxLength, 2 * (w + h) - 5);
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    int fw = rng.Next(3, w + 1), fh = rng.Next(3, h + 1);
                    int ring = 2 * (fw + fh) - 4;
                    // At least fw + fh cells covers two corners, so the frame bends around 3 sides; one cell short of the full ring keeps it open.
                    int lo = Math.Max(fw + fh, Math.Max(s.minLength, s.LongLength)), hi = Math.Min(ring - 1, most);
                    if (lo > hi) continue;
                    int length = rng.Next(lo, hi + 1);
                    int x0 = rng.Next(0, w - fw + 1), y0 = rng.Next(0, h - fh + 1);

                    List<Cell> loop = Ring(x0, y0, fw, fh);
                    if (rng.Next(2) == 0) loop.Reverse();
                    int from = rng.Next(loop.Count);
                    var cells = new List<Cell>(length);
                    for (int k = 0; k < length; k++) cells.Add(loop[(from + k) % loop.Count]);
                    if (!cells.All(isOpen)) continue;

                    List<Cell> ordered = HeadOutward(cells) ?? HeadOutward(Enumerable.Reverse(cells).ToList());
                    if (ordered == null) continue;
                    if (GeneratorSettings.Bends(FromCells(ordered).Path) < s.minBends) continue;
                    return ordered;
                }
                return null;
            }

            List<Cell> HeadOutward(List<Cell> cells)
            {
                Cell a = cells[cells.Count - 2], b = cells[cells.Count - 1];
                Dir head = (Dir)Enumerable.Range(0, 4).First(d => a.Step((Dir)d).Equals(b));
                return HitsSelf(cells, head) ? null : cells;
            }

            /// <summary>Border cells of a rectangle, clockwise from the bottom-left corner.</summary>
            static List<Cell> Ring(int x0, int y0, int fw, int fh)
            {
                var ring = new List<Cell>();
                for (int y = y0; y < y0 + fh; y++) ring.Add(new Cell(x0, y));                    // left side, going up
                for (int x = x0 + 1; x < x0 + fw; x++) ring.Add(new Cell(x, y0 + fh - 1));       // top, going right
                for (int y = y0 + fh - 2; y >= y0; y--) ring.Add(new Cell(x0 + fw - 1, y));      // right side, going down
                for (int x = x0 + fw - 2; x > x0; x--) ring.Add(new Cell(x, y0));                // bottom, going left
                return ring;
            }

            // ----- Full board -----

            /// <summary>Splits the remaining empty cells of the board shape into arrows of minLength..maxLength cells.</summary>
            List<Piece> Partition()
            {
                for (int attempt = 0; attempt < 200; attempt++)
                {
                    // If frames keep leaving gaps that cannot be split, the last attempts go without them.
                    List<List<Cell>> paths = TryPartition(attempt < 150 ? FrameCount : 0);
                    if (paths != null) return paths.Select(FromCells).ToList();
                }
                throw new ArgumentException($"Không chia được hình bảng thành các mũi tên dài {s.minLength}-{s.maxLength} ô. " +
                                            "Hãy nới khoảng độ dài hoặc sửa hình bảng (có chỗ trống quá hẹp).");
            }

            List<List<Cell>> TryPartition(int frames)
            {
                var open = new bool[w * h];
                var left = new List<Cell>();
                foreach (Cell c in usable)
                    if (Owner(c) < 0)
                    {
                        open[c.Y * w + c.X] = true;
                        left.Add(c);
                    }

                bool IsOpen(Cell c) => Inside(c) && open[c.Y * w + c.X];
                int Degree(Cell c) => Enumerable.Range(0, 4).Count(d => IsOpen(c.Step((Dir)d)));
                void Close(Cell c)
                {
                    open[c.Y * w + c.X] = false;
                    left.Remove(c);
                }

                var paths = new List<List<Cell>>();

                // Frames go first, so the arrows split out afterwards fill their inside.
                for (int f = 0; f < frames; f++)
                {
                    List<Cell> frame = FramePath(IsOpen);
                    if (frame == null) break;
                    foreach (Cell c in frame) Close(c);
                    paths.Add(frame);
                }

                // Each path starts from the cell with the fewest exits and prefers stepping into the cell with the fewest exits (Warnsdorff style),
                // so no isolated cells are left enclosed.
                while (left.Count > 0)
                {
                    int least = left.Min(Degree);
                    List<Cell> starts = left.Where(c => Degree(c) == least).ToList();
                    Cell start = starts[rng.Next(starts.Count)];
                    int target = PickLength();
                    var path = new List<Cell> { start };
                    Close(start);
                    while (path.Count < target)
                    {
                        Cell last = path[path.Count - 1];
                        List<Cell> next = Enumerable.Range(0, 4).Select(d => last.Step((Dir)d)).Where(IsOpen).ToList();
                        if (next.Count == 0) break;
                        if (rng.NextDouble() < 0.7)
                        {
                            int m = next.Min(Degree);
                            next = next.Where(c => Degree(c) == m).ToList();
                        }
                        Cell c2 = next[rng.Next(next.Count)];
                        path.Add(c2);
                        Close(c2);
                    }
                    paths.Add(path);
                }

                // A path that is too short joins the end of an adjacent path.
                for (int guard = 0; guard < 400; guard++)
                {
                    List<List<Cell>> shorts = paths.Where(p => p.Count < s.minLength).ToList();
                    if (shorts.Count == 0) return paths;
                    List<Cell> p = shorts[rng.Next(shorts.Count)];
                    List<(int other, List<Cell> joined)> options = Enumerable.Range(0, paths.Count)
                        .Where(j => paths[j] != p)
                        .Select(j => (j, Join(p, paths[j])))
                        .Where(o => o.Item2 != null && o.Item2.Count <= s.maxLength)
                        .ToList();
                    if (options.Count == 0) return null;
                    (int other, List<Cell> joined) pick = options[rng.Next(options.Count)];
                    List<Cell> q = paths[pick.other];
                    paths.Remove(p);
                    paths.Remove(q);
                    paths.Add(pick.joined);
                }
                return null;
            }

            /// <summary>Changes the layout while keeping the board full: flip, move an end cell, merge or split.</summary>
            bool ProposeFull()
            {
                List<int> movable = Enumerable.Range(0, pieces.Count).Where(i => !pieces[i].Locked).ToList();
                if (movable.Count == 0) return false;
                int i = movable[rng.Next(movable.Count)];
                double r = rng.NextDouble();
                if (pieces.Count < s.arrowCount && r < 0.25) return Split(i);
                if (pieces.Count > s.arrowCount && r < 0.25) return Merge(i);

                r = rng.NextDouble();
                if (r < 0.35) return Flip(i);
                if (r < 0.7) return Shift(i);
                if (r < 0.85) return Merge(i);
                return Split(i);
            }

            bool Flip(int i)
            {
                List<Cell> cells = new List<Cell>(pieces[i].Cells);
                cells.Reverse();
                pieces[i] = FromCells(cells);
                Rebuild();
                return true;
            }

            bool Shift(int i)
            {
                List<Cell> from = pieces[i].Cells;
                if (from.Count <= s.minLength) return false;
                bool tail = rng.Next(2) == 0;
                Cell c = tail ? from[0] : from[from.Count - 1];
                var options = new List<(int j, bool atStart)>();
                for (int j = 0; j < pieces.Count; j++)
                {
                    List<Cell> to = pieces[j].Cells;
                    if (j == i || pieces[j].Locked || to.Count >= s.maxLength) continue;
                    if (Adjacent(c, to[0])) options.Add((j, true));
                    if (Adjacent(c, to[to.Count - 1])) options.Add((j, false));
                }
                if (options.Count == 0) return false;
                (int j, bool atStart) pick = options[rng.Next(options.Count)];
                List<Cell> target = new List<Cell>(pieces[pick.j].Cells);
                if (pick.atStart) target.Insert(0, c);
                else target.Add(c);
                pieces[i] = FromCells(tail ? from.Skip(1).ToList() : from.Take(from.Count - 1).ToList());
                pieces[pick.j] = FromCells(target);
                Rebuild();
                return true;
            }

            bool Merge(int i)
            {
                var options = new List<(int j, List<Cell> joined)>();
                for (int j = 0; j < pieces.Count; j++)
                {
                    if (j == i || pieces[j].Locked) continue;
                    List<Cell> joined = Join(pieces[i].Cells, pieces[j].Cells);
                    if (joined != null && joined.Count <= s.maxLength) options.Add((j, joined));
                }
                if (options.Count == 0) return false;
                (int j, List<Cell> joined) pick = options[rng.Next(options.Count)];
                pieces.RemoveAt(Math.Max(i, pick.j));
                pieces.RemoveAt(Math.Min(i, pick.j));
                pieces.Add(FromCells(pick.joined));
                Rebuild();
                return true;
            }

            bool Split(int i)
            {
                List<Cell> cells = pieces[i].Cells;
                if (cells.Count < 2 * s.minLength) return false;
                int k = rng.Next(s.minLength, cells.Count - s.minLength + 1);
                pieces[i] = FromCells(cells.Take(k).ToList());
                pieces.Add(FromCells(cells.Skip(k).ToList()));
                Rebuild();
                return true;
            }

            /// <summary>Joins two paths through two adjacent ends (random choice if there are several ways); null if not adjacent.</summary>
            List<Cell> Join(List<Cell> a, List<Cell> b)
            {
                var ways = new List<List<Cell>>();
                foreach (bool aForward in new[] { true, false })
                    foreach (bool bForward in new[] { true, false })
                    {
                        List<Cell> x = aForward ? a : Enumerable.Reverse(a).ToList();
                        List<Cell> y = bForward ? b : Enumerable.Reverse(b).ToList();
                        if (Adjacent(x[x.Count - 1], y[0])) ways.Add(x.Concat(y).ToList());
                    }
                return ways.Count == 0 ? null : ways[rng.Next(ways.Count)];
            }

            static bool Adjacent(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1;

            static Piece FromCells(List<Cell> cells)
            {
                var steps = new List<Dir>();
                for (int k = 1; k < cells.Count; k++)
                    steps.Add((Dir)Enumerable.Range(0, 4).First(d => cells[k - 1].Step((Dir)d).Equals(cells[k])));
                string path = new string(steps.Select(LevelEditing.Letter).ToArray());
                return new Piece { Cells = cells, Head = steps[steps.Count - 1], Path = path };
            }

            // ----- Grid -----

            // Escape routes run to the frame edge; arrow bodies may only sit on shape cells.
            bool Inside(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < w && c.Y < h;

            int Owner(Cell c) => owner[c.Y * w + c.X];

            void Rebuild()
            {
                for (int i = 0; i < owner.Length; i++) owner[i] = -1;
                for (int i = 0; i < pieces.Count; i++) Claim(pieces[i], i);
            }

            void Claim(Piece p, int index)
            {
                foreach (Cell c in p.Cells) owner[c.Y * w + c.X] = index;
            }

            /// <summary>Recomputes blockers and solves round by round. Returns the number of arrows that cannot be cleared (self-blocked or stuck); 0 clears all.</summary>
            int Evaluate(out int chain, out int free)
            {
                chain = 0;
                free = 0;
                int n = pieces.Count;
                var blockers = new List<int>[n]; // null: blocks itself, can never move
                for (int i = 0; i < n; i++)
                {
                    var list = new List<int>();
                    Piece p = pieces[i];
                    Cell c = p.Cells[p.Cells.Count - 1].Step(p.Head);
                    for (; Inside(c); c = c.Step(p.Head))
                    {
                        int o = Owner(c);
                        if (o == i) { list = null; break; }
                        if (o >= 0 && !list.Contains(o)) list.Add(o);
                    }
                    blockers[i] = list;
                }

                var gone = new bool[n];
                int left = n;
                var round = new List<int>();
                while (left > 0)
                {
                    round.Clear();
                    for (int i = 0; i < n; i++)
                        if (!gone[i] && blockers[i] != null && blockers[i].All(b => gone[b]))
                            round.Add(i);
                    if (round.Count == 0) break;
                    if (chain == 0) free = round.Count;
                    foreach (int i in round) gone[i] = true;
                    left -= round.Count;
                    chain++;
                }
                return left;
            }

            /// <summary>Random walk on empty cells into an arrow that is long enough, bent enough, and does not block itself.</summary>
            Piece RandomPiece()
            {
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    Cell start = usable[rng.Next(usable.Count)];
                    if (Owner(start) >= 0) continue;

                    int length = PickLength();
                    var cells = new List<Cell> { start };
                    var steps = new List<Dir>();
                    Dir dir = (Dir)rng.Next(4);
                    while (cells.Count < length)
                    {
                        Dir? next = NextStep(cells, dir, steps.Count > 0);
                        if (next == null) break;
                        dir = next.Value;
                        steps.Add(dir);
                        cells.Add(cells[cells.Count - 1].Step(dir));
                    }
                    if (cells.Count < s.minLength) continue;

                    string path = new string(steps.Select(LevelEditing.Letter).ToArray());
                    if (GeneratorSettings.Bends(path) < s.minBends) continue;
                    if (HitsSelf(cells, dir)) continue;
                    return new Piece { Cells = cells, Head = dir, Path = path };
                }
                return null;
            }

            Dir? NextStep(List<Cell> cells, Dir dir, bool moved)
            {
                // Prefer going straight over turning so arrows are not too tangled; the first step can go any way.
                Dir left = (Dir)(((int)dir + 3) % 4), right = (Dir)(((int)dir + 1) % 4);
                Dir[] order = !moved || rng.NextDouble() < 0.55
                    ? (rng.Next(2) == 0 ? new[] { dir, left, right } : new[] { dir, right, left })
                    : (rng.Next(2) == 0 ? new[] { left, right, dir } : new[] { right, left, dir });

                Cell last = cells[cells.Count - 1];
                foreach (Dir d in order)
                {
                    Cell c = last.Step(d);
                    if (shape.Contains(c) && Owner(c) < 0 && !cells.Contains(c)) return d;
                }
                return null;
            }

            bool HitsSelf(List<Cell> cells, Dir head)
            {
                for (Cell c = cells[cells.Count - 1].Step(head); Inside(c); c = c.Step(head))
                    if (cells.Contains(c)) return true;
                return false;
            }
        }

        // ---------- Read, write ----------

        static List<Piece> ReadLocked(BoardShape shape, IReadOnlyList<ArrowData> locked)
        {
            var result = new List<Piece>();
            var used = new HashSet<Cell>();
            foreach (ArrowData a in locked ?? Array.Empty<ArrowData>())
            {
                List<Cell> cells = LevelEditing.Cells(a);
                if (cells == null) throw new ArgumentException($"Mũi tên khóa {a.id}: path hỏng.");
                foreach (Cell c in cells)
                    if (!shape.Contains(c) || !used.Add(c))
                        throw new ArgumentException($"Mũi tên khóa {a.id}: ra ngoài hình bảng hoặc chồng lên mũi tên khác.");
                PathText.TryParse(a.path, out List<Dir> steps);
                result.Add(new Piece { Cells = cells, Head = steps[steps.Count - 1], Locked = true, Source = a, Path = a.path });
            }
            return result;
        }

        static GeneratedLevel Build(GeneratorSettings s, BoardShape shape, List<Piece> pieces, IReadOnlyList<ArrowData> locked, IReadOnlyList<string> palette)
        {
            var level = new LevelData
            {
                name = s.name, width = s.width, height = s.height, mask = shape.ToMask(),
                hearts = s.hearts,
                arrows = Array.Empty<ArrowData>(),
            };

            // Locked arrows keep their id and color; new arrows are ordered top to bottom, left to right like existing level files.
            foreach (Piece p in pieces.Where(p => p.Locked))
                level.arrows = level.arrows.Append(Copy(p.Source)).ToArray();
            bool renumber = locked == null || locked.Count == 0;
            int next = 1;
            foreach (Piece p in pieces.Where(p => !p.Locked).OrderByDescending(p => p.Cells[0].Y).ThenBy(p => p.Cells[0].X))
            {
                string id = renumber ? "a" + next++ : LevelEditing.NextId(level);
                string color = palette != null && palette.Count > 0 ? LevelEditing.PickColor(level, p.Cells, palette) : "";
                var a = new ArrowData { id = id, x = p.Cells[0].X, y = p.Cells[0].Y, path = p.Path, color = color };
                level.arrows = level.arrows.Append(a).ToArray();
            }
            level.timeLimit = Math.Max(5, (float)Math.Round(level.arrows.Length * s.secondsPerArrow / 5) * 5);

            LevelReport r = LevelValidator.Validate(level);
            if (!r.IsValid) return null; // cannot happen if the search is correct; skipped just in case

            int cells = pieces.Sum(p => p.Cells.Count);
            int duplicates = pieces.Count - pieces.Select(p => p.Path).Distinct().Count();
            int missingBends = pieces.Where(p => !p.Locked).Sum(p => Math.Max(0, s.minBends - GeneratorSettings.Bends(p.Path)));
            LayoutLook look = ArrowLayout.Measure(level);
            return new GeneratedLevel
            {
                Level = level,
                ArrowCount = r.ArrowCount,
                Chain = r.LongestChain,
                Free = r.InitiallyFree,
                Fill = (float)cells / shape.Count,
                Look = look,
                Score = Score(s, shape.Count, r.ArrowCount, r.LongestChain, r.InitiallyFree, cells, duplicates, look, 0, missingBends),
            };
        }

        static ArrowData Copy(ArrowData a) => new ArrowData { id = a.id, x = a.x, y = a.y, path = a.path, color = a.color };

        static string Signature(LevelData d) =>
            string.Join(";", d.arrows.Select(a => $"{a.x},{a.y},{a.path}").OrderBy(x => x, StringComparer.Ordinal));
    }
}
