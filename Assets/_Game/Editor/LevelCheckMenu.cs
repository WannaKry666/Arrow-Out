using ArrowOut.Core;
using ArrowOut.Data;
using UnityEditor;
using UnityEngine;

namespace ArrowOut.Editor
{
    static class LevelCheckMenu
    {
        [MenuItem("Arrow Out/Kiểm tra các màn")]
        static void CheckAll()
        {
            foreach (LevelFile file in LevelRepository.LoadAll())
            {
                if (file.Data == null)
                {
                    Debug.LogError($"{file.FileName}: {file.ReadError}");
                    continue;
                }
                LevelReport r = LevelValidator.Validate(file.Data);
                if (r.IsValid)
                    Debug.Log($"{file.FileName}: hợp lệ. {r.ArrowCount} mũi tên, chuỗi chặn dài nhất {r.LongestChain}, " +
                              $"đi được ngay {r.InitiallyFree}, {file.Data.timeLimit / r.ArrowCount:0.0} giây mỗi mũi tên.");
                else
                    foreach (string error in r.Errors)
                        Debug.LogError($"{file.FileName}: {error}");
            }
        }
    }
}
