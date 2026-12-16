using System.Collections.Generic;
using System.Linq;

namespace ArrowOut.Core
{
    public sealed class LevelReport
    {
        readonly List<string> errors = new List<string>();

        public IReadOnlyList<string> Errors => errors;
        public bool IsValid => errors.Count == 0;

        /// <summary>Bảng sẵn sàng để chơi; null nếu màn có lỗi.</summary>
        public Board Board { get; internal set; }

        public int ArrowCount { get; internal set; }

        /// <summary>Số lần gỡ liên tiếp phải làm theo thứ tự, tính cả lần cuối. 1 nghĩa là không có gì bị chặn.</summary>
        public int LongestChain { get; internal set; }

        /// <summary>Số mũi tên đi được ngay khi vào màn.</summary>
        public int InitiallyFree { get; internal set; }

        internal void Error(string message) => errors.Add(message);
    }

    /// <summary>Đổi dữ liệu màn thành bảng chơi, đồng thời tìm mọi lỗi khiến màn không chơi được.</summary>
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

            var owner = new Dictionary<Cell, string>(); // ô -> tên vật đang chiếm
            List<Corner> corners = ReadCorners(data, owner, report);
            List<Pipe> pipes = ReadPipes(data, owner, report);
            List<Arrow> arrows = ReadArrows(data, owner, report);
            List<ArrowGroup> groups = ReadGroups(data, arrows, report);

            // Bố cục sai thì đường đi tính ra cũng vô nghĩa.
            if (!report.IsValid) return report;

            TraceRoutes(data, arrows, corners, pipes, report);
            if (!report.IsValid) return report;

            FindBlockers(groups, report);
            if (!report.IsValid) return report;

            MeasureChains(groups, report);
            if (!report.IsValid) return report;

            report.ArrowCount = arrows.Count;
            report.InitiallyFree = groups.Where(g => g.Blockers.Count == 0).Sum(g => g.Arrows.Count);
            report.Board = new Board(data.width, data.height, groups, corners, pipes);
            return report;
        }

        static void CheckSettings(LevelData data, LevelReport report)
        {
            if (data.width < 1 || data.height < 1)
                report.Error($"Kích thước bảng {data.width}x{data.height} không hợp lệ.");
            if (!(data.timeLimit > 0)) report.Error("timeLimit phải lớn hơn 0.");
            if (data.hearts < 1) report.Error("hearts phải từ 1 trở lên.");
            if (data.hints < 0) report.Error("hints không được âm.");
            if (data.arrows == null || data.arrows.Length == 0) report.Error("Màn không có mũi tên nào.");
        }

        static List<Corner> ReadCorners(LevelData data, Dictionary<Cell, string> owner, LevelReport report)
        {
            var result = new List<Corner>();
            foreach (CornerData c in data.corners ?? new CornerData[0])
            {
                string label = $"Góc tại ({c.x},{c.y})";
                if (!PathText.TryParse(c.open, out List<Dir> open) || open.Count != 2 ||
                    !open[0].IsPerpendicularTo(open[1]))
                {
                    report.Error($"{label}: open = \"{c.open}\" phải là 2 cạnh vuông góc, ví dụ \"LU\".");
                    continue;
                }
                var cell = new Cell(c.x, c.y);
                Claim(new[] { cell }, label, data, owner, report);
                result.Add(new Corner { Cell = cell, OpenA = open[0], OpenB = open[1] });
            }
            return result;
        }

        static List<Pipe> ReadPipes(LevelData data, Dictionary<Cell, string> owner, LevelReport report)
        {
            var result = new List<Pipe>();
            foreach (PipeData p in data.pipes ?? new PipeData[0])
            {
                string label = $"Ống tại ({p.x},{p.y})";
                if (!TryReadPath(p.path, label, report, out List<Dir> steps)) continue;
                List<Cell> cells = PathText.Walk(new Cell(p.x, p.y), steps);
                Claim(cells, label, data, owner, report);
                result.Add(new Pipe { Cells = cells, Steps = steps });
            }
            return result;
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
                else if (owner.TryGetValue(c, out string other))
                    report.Error(other == label
                        ? $"{label}: tự đè lên mình tại ô {c}."
                        : $"{label}: chồng lên {other} tại ô {c}.");
                else
                    owner[c] = label;
            }
        }

        static List<ArrowGroup> ReadGroups(LevelData data, List<Arrow> arrows, LevelReport report)
        {
            var byId = arrows.ToDictionary(a => a.Id);
            var groups = new List<ArrowGroup>();

            foreach (LinkData link in data.links ?? new LinkData[0])
            {
                string label = $"Liên kết {link.a}-{link.b}";
                if (link.a == null || link.b == null ||
                    !byId.TryGetValue(link.a, out Arrow a) || !byId.TryGetValue(link.b, out Arrow b))
                    report.Error($"{label}: không tìm thấy mũi tên.");
                else if (a == b)
                    report.Error($"{label}: mũi tên không thể nối với chính nó.");
                else if (a.Group != null || b.Group != null)
                    report.Error($"{label}: mỗi mũi tên chỉ được nằm trong một cặp.");
                else
                    groups.Add(NewGroup(a, b));
            }

            groups.AddRange(arrows.Where(a => a.Group == null).Select(a => NewGroup(a)));
            return groups;
        }

        static ArrowGroup NewGroup(params Arrow[] arrows)
        {
            var group = new ArrowGroup { Arrows = arrows };
            foreach (Arrow a in arrows) a.Group = group;
            return group;
        }

        static void TraceRoutes(LevelData data, List<Arrow> arrows, List<Corner> corners, List<Pipe> pipes,
            LevelReport report)
        {
            var cornerAt = corners.ToDictionary(c => c.Cell);
            var pipeAt = new Dictionary<Cell, Pipe>();
            foreach (Pipe p in pipes)
                foreach (Cell c in p.Cells)
                    pipeAt[c] = p;

            foreach (Arrow a in arrows)
            {
                a.Route = PathTracer.Trace(data.width, data.height, a.Body, a.HeadDir, cornerAt, pipeAt);
                switch (a.Route.End)
                {
                    case RouteEnd.HitsObstacle:
                        report.Error($"Mũi tên {a.Id}: đâm vào góc hoặc ống nên không bao giờ thoát được.");
                        break;
                    case RouteEnd.HitsSelf:
                        report.Error($"Mũi tên {a.Id}: tự chặn đường của chính nó.");
                        break;
                }
            }
        }

        static void FindBlockers(List<ArrowGroup> groups, LevelReport report)
        {
            var arrowAt = new Dictionary<Cell, Arrow>();
            foreach (Arrow a in groups.SelectMany(g => g.Arrows))
                foreach (Cell c in a.Body)
                    arrowAt[c] = a;

            foreach (ArrowGroup g in groups)
            {
                var blockers = new HashSet<ArrowGroup>();
                foreach (Arrow a in g.Arrows)
                    foreach (Cell c in a.Route.Cells)
                        if (arrowAt.TryGetValue(c, out Arrow other))
                            blockers.Add(other.Group);

                if (blockers.Remove(g))
                    report.Error($"Cặp {string.Join("-", g.Arrows)}: hai mũi tên cản đường nhau.");
                g.Blockers = blockers;
            }
        }

        /// <summary>Gỡ theo từng lượt mọi nhóm đang tự do. Số lượt là chuỗi dài nhất; còn sót là chặn nhau thành vòng.</summary>
        static void MeasureChains(List<ArrowGroup> groups, LevelReport report)
        {
            var left = new HashSet<ArrowGroup>(groups);
            int rounds = 0;
            while (left.Count > 0)
            {
                List<ArrowGroup> free = left.Where(g => !g.Blockers.Any(left.Contains)).ToList();
                if (free.Count == 0)
                {
                    IEnumerable<string> ids = groups.Where(left.Contains).SelectMany(g => g.Arrows).Select(a => a.Id);
                    report.Error($"Màn không giải được: các mũi tên {string.Join(", ", ids)} chặn nhau thành vòng tròn hoặc kẹt sau vòng đó.");
                    return;
                }
                left.ExceptWith(free);
                rounds++;
            }
            report.LongestChain = rounds;
        }
    }
}
