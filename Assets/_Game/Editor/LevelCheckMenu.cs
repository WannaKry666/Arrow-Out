using System.Collections.Generic;
using System.IO;
using ArrowOut.Core;
using ArrowOut.Data;
using UnityEditor;
using UnityEngine;

namespace ArrowOut.Editor
{
    static class LevelCheckMenu
    {
        [MenuItem("Arrow Out/Check Levels")]
        static void CheckAll()
        {
            if (LevelCatalogFile.Refresh()) Debug.Log("Đã cập nhật danh mục màn.");
            foreach (string path in LevelFiles.List(LevelFiles.LevelsFolder))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                LevelFile file = LevelFiles.Read(path);
                List<string> problems = LevelChecks.Problems(file);
                if (problems.Count > 0)
                {
                    foreach (string error in problems) Debug.LogError($"{name}: {error}");
                    continue;
                }
                LevelReport r = LevelValidator.Validate(file.Data);
                Debug.Log($"{name}: hợp lệ. {r.ArrowCount} mũi tên, chuỗi chặn dài nhất {r.LongestChain}, " +
                          $"đi được ngay {r.InitiallyFree}, {file.Data.timeLimit / r.ArrowCount:0.0} giây mỗi mũi tên.");
            }
        }
    }
}
