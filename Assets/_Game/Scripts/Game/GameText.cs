using System.Collections.Generic;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>
    /// Text shown to players, read from Resources/Texts/vi.txt so scripts only hold keys.
    /// Each line of the file is "key = text"; {0}, {1} are filled in with string.Format.
    /// </summary>
    public static class GameText
    {
        public const string Resource = "Texts/vi";

        public const string LevelTitle = "level.title";
        public const string LevelPlayTest = "level.playTest";
        public const string WinAllCleared = "win.allCleared";
        public const string WinPerfect = "win.perfect";
        public const string WinGreat = "win.great";
        public const string WinGood = "win.good";
        public const string WinRewards = "win.rewards";
        public const string OutOfTimeTitle = "lose.outOfTime.title";
        public const string OutOfTimeMessage = "lose.outOfTime.message";
        public const string OutOfHeartsTitle = "lose.outOfHearts.title";
        public const string OutOfHeartsMessage = "lose.outOfHearts.message";
        public const string PausedTitle = "paused.title";
        public const string PausedMessage = "paused.message";
        public const string ExitTitle = "exit.title";
        public const string ExitMessage = "exit.message";
        public const string Replay = "button.replay";
        public const string Continue = "button.continue";
        public const string Resume = "button.resume";
        public const string Menu = "button.menu";
        public const string Exit = "button.exit";
        public const string FreezeLabel = "freeze.label";
        public const string FreezeCountdown = "freeze.countdown";
        public const string BoosterHint = "booster.hint";
        public const string BoosterFreeze = "booster.freeze";
        public const string WinReward = "win.reward";
        public const string ShopTitle = "shop.title";
        public const string ShopItem = "shop.item";
        public const string ShopOwned = "shop.owned";

        static Dictionary<string, string> texts;

        /// <summary>The text for a key, formatted with the given values. A missing key logs an error and returns the key itself.</summary>
        public static string Get(string key, params object[] values)
        {
            if (texts == null) texts = Parse(Resources.Load<TextAsset>(Resource)?.text ?? "");
            if (!texts.TryGetValue(key, out string text))
            {
                Debug.LogError($"Missing text key \"{key}\" in Resources/{Resource}.txt");
                return key;
            }
            return values.Length == 0 ? text : string.Format(text, values);
        }

        /// <summary>Reads "key = text" lines, skipping blank lines and # comments.</summary>
        public static Dictionary<string, string> Parse(string content)
        {
            var result = new Dictionary<string, string>();
            foreach (string raw in content.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int split = line.IndexOf('=');
                if (split <= 0) continue;
                result[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
            }
            return result;
        }
    }
}
