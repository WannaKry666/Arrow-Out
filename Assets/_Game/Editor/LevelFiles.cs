using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ArrowOut.Core;
using ArrowOut.Data;
using ArrowOut.Game;
using UnityEditor;

namespace ArrowOut.Editor
{
    /// <summary>Reads and writes level files for the level editor. Paths are relative to the project folder, like "Assets/...".</summary>
    static class LevelFiles
    {
        public const string LevelsFolder = "Assets/_Game/Resources/Levels";

        // Outside Resources so the game does not load it; levels that still have errors can only be saved here.
        public const string DraftsFolder = "Assets/_Game/Editor/LevelDrafts";

        static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public static List<string> List(string folder) =>
            Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.json").Select(Normalize).OrderBy(p => p, StringComparer.Ordinal).ToList()
                : new List<string>();

        public static bool IsInLevels(string path) =>
            Normalize(Path.GetDirectoryName(path) ?? "").Equals(LevelsFolder, StringComparison.OrdinalIgnoreCase);

        public static LevelFile Read(string path) =>
            LevelRepository.Parse(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path, Utf8NoBom));

        public static void Write(string path, string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, json, Utf8NoBom);
            AssetDatabase.ImportAsset(path);
        }

        /// <summary>Next free name in the Levels folder, for example level_06.</summary>
        public static string NextLevelName()
        {
            int max = 0;
            foreach (string p in List(LevelsFolder))
            {
                Match m = Regex.Match(Path.GetFileNameWithoutExtension(p), @"^level_(\d+)$");
                if (m.Success) max = Math.Max(max, int.Parse(m.Groups[1].Value));
            }
            return $"level_{max + 1:00}";
        }

        /// <summary>Seconds per arrow, averaged over the valid levels in the Levels folder; 0 if there are none.</summary>
        public static float AverageSecondsPerArrow()
        {
            var values = new List<float>();
            foreach (string p in List(LevelsFolder))
            {
                LevelData d = Read(p).Data;
                if (d == null) continue;
                LevelReport r = LevelValidator.Validate(d);
                if (r.IsValid) values.Add(d.timeLimit / r.ArrowCount);
            }
            return values.Count == 0 ? 0 : values.Average();
        }

        public static LevelData NewLevel() => new LevelData
        {
            name = "Màn mới", width = 6, height = 6, timeLimit = 60, hearts = 3, gold = GameConfig.Current.defaultLevelGold
        };

        static string Normalize(string path) => path.Replace('\\', '/');
    }
}
