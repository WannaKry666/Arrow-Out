using System.Collections.Generic;

namespace ArrowOut.Core
{
    public enum RouteEnd
    {
        Exit,          // ra khỏi bảng
        HitsObstacle,  // đâm vào cạnh kín của góc hoặc thân ống
        HitsSelf       // đâm vào thân của chính nó
    }

    public sealed class Route
    {
        /// <summary>Các ô đầu mũi tên đi qua, không tính ô đang đứng và ô ngoài bảng.</summary>
        public IReadOnlyList<Cell> Cells { get; internal set; }
        public RouteEnd End { get; internal set; }
        public Dir ExitDir { get; internal set; }
    }

    public static class PathTracer
    {
        /// <summary>Đi từ đầu mũi tên theo góc và ống, bỏ qua các mũi tên khác.</summary>
        public static Route Trace(
            int width, int height, IReadOnlyList<Cell> body, Dir dir,
            IReadOnlyDictionary<Cell, Corner> corners, IReadOnlyDictionary<Cell, Pipe> pipes)
        {
            var cells = new List<Cell>();
            var own = new HashSet<Cell>(body);
            var lastVisit = new Dictionary<Cell, int>();
            Cell at = body[body.Count - 1];

            Route Finish(RouteEnd end) => new Route { Cells = cells, End = end, ExitDir = dir };

            // false nếu đầu mũi tên sẽ chạm phần thân còn đang kéo qua ô này.
            bool Enter(Cell c)
            {
                if (lastVisit.TryGetValue(c, out int before) && cells.Count - before < body.Count) return false;
                lastVisit[c] = cells.Count;
                cells.Add(c);
                return true;
            }

            // Luôn dừng: góc và ống đi ngược lại được, nên đường khép vòng chỉ có thể quay về đúng
            // đầu mũi tên, và đó là HitsSelf.
            while (true)
            {
                Cell next = at.Step(dir);
                if (next.X < 0 || next.Y < 0 || next.X >= width || next.Y >= height) return Finish(RouteEnd.Exit);

                // Thân ban đầu luôn tính là vật cản, kể cả phần đuôi đã kịp rời đi:
                // người chơi nhìn bảng là biết ngay, không phải nhẩm độ dài.
                if (own.Contains(next)) return Finish(RouteEnd.HitsSelf);

                if (corners.TryGetValue(next, out Corner corner))
                {
                    Dir side = dir.Opposite();
                    Dir turned;
                    if (side == corner.OpenA) turned = corner.OpenB;
                    else if (side == corner.OpenB) turned = corner.OpenA;
                    else return Finish(RouteEnd.HitsObstacle);

                    if (!Enter(next)) return Finish(RouteEnd.HitsSelf);
                    at = next;
                    dir = turned;
                }
                else if (pipes.TryGetValue(next, out Pipe pipe))
                {
                    int last = pipe.Cells.Count - 1;
                    if (next.Equals(pipe.Cells[0]) && dir == pipe.Steps[0])
                    {
                        for (int i = 0; i <= last; i++)
                            if (!Enter(pipe.Cells[i])) return Finish(RouteEnd.HitsSelf);
                        at = pipe.Cells[last];
                        dir = pipe.Steps[last - 1];
                    }
                    else if (next.Equals(pipe.Cells[last]) && dir == pipe.Steps[last - 1].Opposite())
                    {
                        for (int i = last; i >= 0; i--)
                            if (!Enter(pipe.Cells[i])) return Finish(RouteEnd.HitsSelf);
                        at = pipe.Cells[0];
                        dir = pipe.Steps[0].Opposite();
                    }
                    else return Finish(RouteEnd.HitsObstacle);
                }
                else
                {
                    if (!Enter(next)) return Finish(RouteEnd.HitsSelf);
                    at = next;
                }
            }
        }
    }
}
