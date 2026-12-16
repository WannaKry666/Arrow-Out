using System;
using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Data
{
    public sealed class LevelFile
    {
        public string FileName { get; internal set; }

        /// <summary>Null nếu file không phải JSON hợp lệ; khi đó xem <see cref="ReadError"/>.</summary>
        public LevelData Data { get; internal set; }
        public string ReadError { get; internal set; }
    }

    /// <summary>Nạp mọi file JSON trong Resources/Levels, xếp theo tên file. Thêm màn mới chỉ cần thêm file.</summary>
    public static class LevelRepository
    {
        const string Folder = "Levels";

        public static List<LevelFile> LoadAll() =>
            Resources.LoadAll<TextAsset>(Folder)
                .OrderBy(t => t.name, StringComparer.Ordinal)
                .Select(t => Parse(t.name, t.text))
                .ToList();

        public static LevelFile Parse(string fileName, string json)
        {
            try
            {
                return new LevelFile { FileName = fileName, Data = JsonUtility.FromJson<LevelData>(json) };
            }
            catch (ArgumentException e)
            {
                return new LevelFile { FileName = fileName, ReadError = "JSON sai cú pháp: " + e.Message };
            }
        }
    }
}
