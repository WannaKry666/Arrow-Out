using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using ArrowOut.Core;
using UnityEngine;

[assembly: InternalsVisibleTo("ArrowOut.Tests.EditMode")]

namespace ArrowOut.Data
{
    /// <summary>
    /// One level file. Its content is only read the first time <see cref="Data"/> or <see cref="ReadError"/> is needed,
    /// so however many levels there are, startup only pays for reading the catalog.
    /// </summary>
    public sealed class LevelFile
    {
        readonly Func<string> readText; // returns null if the file is not found
        LevelData data;
        string readError;

        internal LevelFile(string fileName, Func<string> readText)
        {
            FileName = fileName;
            this.readText = readText;
        }

        public string FileName { get; }

        /// <summary>Whether the file content has been read.</summary>
        public bool IsLoaded { get; private set; }

        /// <summary>Null if the file could not be read; see <see cref="ReadError"/> then.</summary>
        public LevelData Data
        {
            get
            {
                Load();
                return data;
            }
        }

        public string ReadError
        {
            get
            {
                Load();
                return readError;
            }
        }

        void Load()
        {
            if (IsLoaded) return;
            IsLoaded = true;
            string json = readText();
            if (json == null)
            {
                readError = "Không tìm thấy file màn.";
                return;
            }
            try
            {
                data = JsonUtility.FromJson<LevelData>(json);
            }
            catch (ArgumentException e)
            {
                readError = "JSON sai cú pháp: " + e.Message;
            }
        }
    }

    /// <summary>
    /// Level list from Resources/LevelCatalog.txt, one file name in Resources/Levels per line.
    /// The editor rewrites the catalog whenever level files change and before a build, so adding a level only needs a new file.
    /// </summary>
    public static class LevelRepository
    {
        public const string Folder = "Levels";
        public const string CatalogResource = "LevelCatalog";

        /// <summary>Every level in catalog order. No level content is read yet.</summary>
        public static List<LevelFile> ListAll()
        {
            var catalog = Resources.Load<TextAsset>(CatalogResource);
            if (catalog == null)
            {
                Debug.LogError($"Thiếu Resources/{CatalogResource}.txt, chưa có màn nào để chơi.");
                return new List<LevelFile>();
            }
            List<string> names = ReadCatalog(catalog.text);
            Resources.UnloadAsset(catalog);
            return names.Select(n => new LevelFile(n, () => ReadResource(n))).ToList();
        }

        /// <summary>A level read from a JSON string, for example the level editor's play-test file.</summary>
        public static LevelFile Parse(string fileName, string json)
        {
            var file = new LevelFile(fileName, () => json);
            _ = file.Data; // read now so syntax errors surface at the call
            return file;
        }

        /// <summary>Catalog content for the given file names: sorted by name, one per line.</summary>
        public static string CatalogText(IEnumerable<string> fileNames) =>
            string.Concat(fileNames.OrderBy(n => n, StringComparer.Ordinal).Select(n => n + "\n"));

        public static List<string> ReadCatalog(string text) =>
            text.Split('\n').Select(l => l.Trim()).Where(l => l != "").ToList();

        static string ReadResource(string fileName)
        {
            var asset = Resources.Load<TextAsset>(Folder + "/" + fileName);
            if (asset == null) return null;
            string text = asset.text;
            Resources.UnloadAsset(asset);
            return text;
        }
    }
}
