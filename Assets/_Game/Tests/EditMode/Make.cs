using ArrowOut.Core;

namespace ArrowOut.Tests
{
    /// <summary>Builds small levels for tests.</summary>
    static class Make
    {
        public static LevelData Level(int width, int height, params ArrowData[] arrows) => new LevelData
        {
            name = "test", width = width, height = height, timeLimit = 10, hearts = 3, arrows = arrows
        };

        public static ArrowData Arrow(string id, int x, int y, string path) =>
            new ArrowData { id = id, x = x, y = y, path = path };

        /// <param name="boosters">The player's stock; null gives 1 hint and 1 freeze.</param>
        public static GameSession Playing(LevelData level, BoosterStock boosters = null)
        {
            var session = new GameSession(level, boosters ?? new BoosterStock(1, 1));
            session.Begin();
            return session;
        }
    }
}
