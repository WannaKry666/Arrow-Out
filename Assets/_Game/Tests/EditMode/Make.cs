using ArrowOut.Core;

namespace ArrowOut.Tests
{
    /// <summary>Dựng màn nhỏ cho test.</summary>
    static class Make
    {
        public static LevelData Level(int width, int height, params ArrowData[] arrows) => new LevelData
        {
            name = "test", width = width, height = height, timeLimit = 10, hints = 1, hearts = 3, arrows = arrows
        };

        public static ArrowData Arrow(string id, int x, int y, string path) =>
            new ArrowData { id = id, x = x, y = y, path = path };

        public static LevelData With(this LevelData level, params CornerData[] corners)
        {
            level.corners = corners;
            return level;
        }

        public static LevelData With(this LevelData level, params PipeData[] pipes)
        {
            level.pipes = pipes;
            return level;
        }

        public static LevelData Linked(this LevelData level, string a, string b)
        {
            level.links = new[] { new LinkData { a = a, b = b } };
            return level;
        }

        public static CornerData Corner(int x, int y, string open) => new CornerData { x = x, y = y, open = open };

        public static PipeData Pipe(int x, int y, string path) => new PipeData { x = x, y = y, path = path };

        public static GameSession Playing(LevelData level)
        {
            var session = new GameSession(level);
            session.Begin();
            return session;
        }
    }
}
