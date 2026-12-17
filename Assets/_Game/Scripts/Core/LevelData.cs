using System;

namespace ArrowOut.Core
{
    // Maps 1:1 to a level JSON file. Field names are the JSON keys.

    [Serializable]
    public class LevelData
    {
        /// <summary>Value of <see cref="gold"/> when the file does not set it.</summary>
        public const int NoGold = -1;

        public string name = "";
        public int width;
        public int height;
        public float timeLimit;
        public int hearts = 3;
        public int gold = NoGold; // gold for the first win; NoGold means use the default in GameConfig
        public string tip = "";  // hint text shown above the board, may be empty
        public bool guide;       // hand pointer on the first few arrows
        public string[] mask;    // board shape, see BoardShape; empty means a full rectangle
        public ArrowData[] arrows = Array.Empty<ArrowData>();
    }

    [Serializable]
    public class ArrowData
    {
        public string id;
        public int x;        // tail cell
        public int y;
        public string path;  // steps from tail to head: U, D, L, R
        public string color;
    }
}
