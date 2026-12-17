using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("ArrowOut.Tests.PlayMode")]

namespace ArrowOut.Data
{
    /// <summary>Remembers which levels were won. Keyed by file name so adding levels does not lose old progress.</summary>
    public static class Progress
    {
        // Tests change the prefix so they do not touch the player's real progress.
        internal static string KeyPrefix = "won.";

        public static bool IsWon(LevelFile level) => PlayerPrefs.GetInt(KeyPrefix + level.FileName, 0) == 1;

        public static void MarkWon(LevelFile level)
        {
            PlayerPrefs.SetInt(KeyPrefix + level.FileName, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Forgets that this level was won. Used by the level picker in the Editor.</summary>
        public static void Forget(LevelFile level)
        {
            PlayerPrefs.DeleteKey(KeyPrefix + level.FileName);
            PlayerPrefs.Save();
        }

        /// <summary>The first level is always open; later levels open once the previous one (or itself) is won.</summary>
        public static bool IsUnlocked(IReadOnlyList<LevelFile> levels, int index) =>
            index == 0 || IsWon(levels[index - 1]) || IsWon(levels[index]);
    }
}
