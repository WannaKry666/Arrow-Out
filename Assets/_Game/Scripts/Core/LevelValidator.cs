using System.Collections.Generic;
using System.Linq;

namespace ArrowOut.Core
{
    public sealed class LevelReport
    {
        readonly List<string> errors = new List<string>();

        public IReadOnlyList<string> Errors => errors;
        public bool IsValid => errors.Count == 0;

        /// <summary>The board ready to play; null if the level has errors.</summary>
        public Board Board { get; internal set; }

        public int ArrowCount { get; internal set; }

        /// <summary>Number of removals that must happen in order, counting the last one. 1 means nothing is blocked.</summary>
        public int LongestChain { get; internal set; }

        /// <summary>Number of arrows free to move when the level starts.</summary>
        public int InitiallyFree { get; internal set; }

        /// <summary>Round-by-round solve order. Present even when arrows block each other in a loop, so the tool can show stuck arrows;
        /// null if an error happened before this step (off the board, overlapping, self-blocking).</summary>
        public SolveOrder Order { get; internal set; }

        internal void Error(string message) => errors.Add(message);
    }

    /// <summary>Turns level data into a playable board while finding every error that makes the level unplayable.</summary>
    public static class LevelValidator
    {
        public static LevelReport Validate(LevelData data)
        {
            var report = new LevelReport();
            if (data == null)
            {
                report.Error("Không có dữ liệu màn.");
                return report;
            }

            CheckSettings(data, report);
            if (data.width < 1 || data.height < 1) return report;
            // With a broken mask we cannot tell which cells belong to the board, so checking arrows is pointless.
            List<string> maskProblems = BoardShape.MaskProblems(data);
            foreach (string e in maskProblems) report.Error(e);
            if (maskProblems.Count > 0) return report;

            var owner = new Dictionary<Cell, string>(); // cell -> name of the piece occupying it
            List<Arrow> arrows = ReadArrows(data, owner, report);

            // With a broken layout the computed routes are meaningless too.
            if (!report.IsValid) return report;

            TraceRoutes(data, arrows, report);
            if (!report.IsValid) return report;

            FindBlockers(arrows);
            MeasureChains(arrows, report);
            if (!report.IsValid) return report;

            report.ArrowCount = arrows.Count;
            report.InitiallyFree = arrows.Count(a => a.Blockers.Count == 0);
            report.Board = new Board(BoardShape.Of(data), arrows);
            return report;
        }

        static void CheckSettings(LevelData data, LevelReport report)
        {
            if (data.width < 1 || data.height < 1)
                report.Error($"Kích thước bảng {data.width}x{data.height} không hợp lệ.");
            if (!(data.timeLimit > 0)) report.Error("timeLimit phải lớn hơn 0.");
            if (data.hearts < 1) report.Error("hearts phải từ 1 trở lên.");
            if (data.gold < 0 && data.gold != LevelData.NoGold) report.Error("gold không được âm.");
            if (data.arrows == null || data.arrows.Length == 0) report.Error("Màn không có mũi tên nào.");
        }

        static List<Arrow> ReadArrows(LevelData data, Dictionary<Cell, string> owner, LevelReport report)
        {
            var result = new List<Arrow>();
            var ids = new HashSet<string>();
            foreach (ArrowData a in data.arrows ?? new ArrowData[0])
            {
                if (string.IsNullOrEmpty(a.id))
                {
                    report.Error($"Mũi tên tại ({a.x},{a.y}) thiếu id.");
                    continue;
                }
                string label = $"Mũi tên {a.id}";
                if (!ids.Add(a.id))
                {
                    report.Error($"{label}: id bị trùng.");
                    continue;
                }
                if (!TryReadPath(a.path, label, report, out List<Dir> steps)) continue;
                List<Cell> body = PathText.Walk(new Cell(a.x, a.y), steps);
                Claim(body, label, data, owner, report);
                result.Add(new Arrow { Id = a.id, Color = a.color, Body = body, HeadDir = steps[steps.Count - 1] });
            }
            return result;
        }

        static bool TryReadPath(string text, string label, LevelReport report, out List<Dir> steps)
        {
            if (PathText.TryParse(text, out steps) && steps.Count > 0) return true;
            report.Error($"{label}: path = \"{text}\" phải có ít nhất 1 bước và chỉ gồm U, D, L, R.");
            return false;
        }

        static void Claim(IEnumerable<Cell> cells, string label, LevelData data,
            Dictionary<Cell, string> owner, LevelReport report)
        {
            foreach (Cell c in cells)
            {
                if (c.X < 0 || c.Y < 0 || c.X >= data.width || c.Y >= data.height)
                    report.Error($"{label}: ô {c} nằm ngoài bảng.");
                else if (!BoardShape.Contains(data, c))
                    report.Error($"{label}: ô {c} nằm ngoài hình bảng.");
                else if (owner.TryGetValue(c, out string other))
                    report.Error(other == label
                        ? $"{label}: tự đè lên mình tại ô {c}."
                        : $"{label}: chồng lên {other} tại ô {c}.");
                else
                    owner[c] = label;
            }
        }

        static void TraceRoutes(LevelData data, List<Arrow> arrows, LevelReport report)
        {
            foreach (Arrow a in arrows)
            {
                a.Route = PathTracer.Trace(data.width, data.height, a.Body, a.HeadDir);
                if (a.Route == null) report.Error($"Mũi tên {a.Id}: tự chặn đường của chính nó.");
            }
        }

        static void FindBlockers(List<Arrow> arrows)
        {
            var arrowAt = new Dictionary<Cell, Arrow>();
            foreach (Arrow a in arrows)
                foreach (Cell c in a.Body)
                    arrowAt[c] = a;

            foreach (Arrow a in arrows)
            {
                var blockers = new HashSet<Arrow>();
                foreach (Cell c in a.Route)
                    if (arrowAt.TryGetValue(c, out Arrow other))
                        blockers.Add(other);
                a.Blockers = blockers;
            }
        }

        /// <summary>The number of rounds is the longest chain; anything left over is blocked in a loop.</summary>
        static void MeasureChains(List<Arrow> arrows, LevelReport report)
        {
            SolveOrder order = SolveOrder.Compute(arrows);
            report.Order = order;
            if (!order.Solvable)
            {
                IEnumerable<string> ids = order.Stuck.Select(a => a.Id);
                report.Error($"Màn không giải được: các mũi tên {string.Join(", ", ids)} chặn nhau thành vòng tròn hoặc kẹt sau vòng đó.");
                return;
            }
            report.LongestChain = order.Rounds.Count;
        }
    }
}
