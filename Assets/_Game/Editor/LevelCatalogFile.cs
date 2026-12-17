using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ArrowOut.Data;
using UnityEditor;
using UnityEngine;

namespace ArrowOut.Editor
{
    /// <summary>Resources/LevelCatalog.txt: the list of level files the game reads at startup, instead of loading every level.</summary>
    static class LevelCatalogFile
    {
        public const string AssetPath = "Assets/_Game/Resources/" + LevelRepository.CatalogResource + ".txt";

        /// <summary>Names of the level files currently in the Levels folder.</summary>
        public static List<string> NamesOnDisk() =>
            LevelFiles.List(LevelFiles.LevelsFolder).Select(Path.GetFileNameWithoutExtension).ToList();

        /// <summary>Rewrites the catalog to match the Levels folder. Returns true if anything changed.</summary>
        public static bool Refresh()
        {
            string text = LevelRepository.CatalogText(NamesOnDisk());
            if (File.Exists(AssetPath) && File.ReadAllText(AssetPath) == text) return false;
            File.WriteAllText(AssetPath, text, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(AssetPath);
            return true;
        }
    }

    /// <summary>
    /// Watches the Levels folder: adding, deleting or renaming a file updates the catalog;
    /// a file just edited (even by hand outside the level editor) is checked right away, with errors reported to the Console.
    /// </summary>
    sealed class LevelFolderWatcher : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool changed = false;
            foreach (string path in imported.Concat(moved))
            {
                if (!IsLevel(path)) continue;
                changed = true;
                foreach (string e in LevelChecks.Problems(LevelFiles.Read(path)))
                    Debug.LogError($"{Path.GetFileNameWithoutExtension(path)}: {e}");
            }
            changed |= deleted.Concat(movedFrom).Any(IsLevel);
            if (changed) LevelCatalogFile.Refresh();
        }

        static bool IsLevel(string path) => path.EndsWith(".json") && LevelFiles.IsInLevels(path);
    }
}
