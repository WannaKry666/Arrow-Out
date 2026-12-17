using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using ArrowOut.Core;
using ArrowOut.Data;
using ArrowOut.Game;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

[assembly: InternalsVisibleTo("ArrowOut.Tests.EditMode")]

namespace ArrowOut.Editor
{
    /// <summary>
    /// Level checks in the Editor. Builds do not re-check at startup, so every broken level must be stopped here.
    /// </summary>
    static class LevelChecks
    {
        /// <summary>Problems with one level: unreadable, breaks the rules, or uses a color missing from GameConfig. Empty if playable.</summary>
        public static List<string> Problems(LevelFile file)
        {
            if (file.Data == null) return new List<string> { file.ReadError };
            var problems = new List<string>(LevelValidator.Validate(file.Data).Errors);
            GameConfig config = GameConfig.Current; // null while Unity has not finished loading assets, right after opening the project
            if (config == null) return problems;
            foreach (ArrowData a in file.Data.arrows ?? new ArrowData[0])
                if (!config.HasArrowColor(a.color))
                    problems.Add($"Mũi tên {a.id}: không có màu \"{a.color}\" trong GameConfig.");
            return problems;
        }

        /// <summary>Problems with every level in the Levels folder, each line starting with the file name.</summary>
        public static List<string> AllProblems()
        {
            List<string> paths = LevelFiles.List(LevelFiles.LevelsFolder);
            if (paths.Count == 0) return new List<string> { $"Thư mục {LevelFiles.LevelsFolder} chưa có màn nào." };
            return paths.SelectMany(p => Problems(LevelFiles.Read(p)).Select(e => $"{Path.GetFileNameWithoutExtension(p)}: {e}"))
                .ToList();
        }
    }

    /// <summary>Before a build: rewrites the level catalog and stops the build if any level is broken.</summary>
    sealed class LevelBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            LevelCatalogFile.Refresh();
            List<string> problems = LevelChecks.AllProblems();
            if (problems.Count > 0)
                throw new BuildFailedException("Có màn lỗi, dừng build:\n" + string.Join("\n", problems));
        }
    }
}
