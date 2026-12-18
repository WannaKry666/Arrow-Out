using System.Collections.Generic;
using ArrowOut.Data;
using ArrowOut.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Progress = ArrowOut.Data.Progress;

namespace ArrowOut.Editor
{
    /// <summary>
    /// Picks any level to play in the Editor, including won ones (the game menu only opens the first level not yet won).
    /// The level runs as in real play: a win saves progress and there is a Next button.
    /// </summary>
    sealed class LevelPickerWindow : EditorWindow
    {
        const string GameScene = "Assets/_Game/Scenes/Game.unity";

        struct Entry
        {
            public LevelFile File;
            public string Error;  // read error, empty when the file reads
            public bool Valid;
        }

        readonly List<Entry> entries = new List<Entry>();
        Vector2 scroll;

        [MenuItem("Arrow Out/Level Picker")]
        static void Open() => GetWindow<LevelPickerWindow>("Level Picker");

        void OnEnable()
        {
            minSize = new Vector2(320, 200);
            Refresh();
        }

        void OnFocus() => Refresh();

        void Refresh()
        {
            entries.Clear();
            foreach (string path in LevelFiles.List(LevelFiles.LevelsFolder))
            {
                LevelFile file = LevelFiles.Read(path);
                List<string> problems = LevelChecks.Problems(file);
                entries.Add(new Entry
                {
                    File = file,
                    Error = file.Data != null ? "" : file.ReadError,
                    Valid = problems.Count == 0,
                });
            }
            Repaint();
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField(EditorApplication.isPlaying
                    ? "Đang chơi: bấm một màn để nhảy sang màn đó."
                    : "Bấm một màn để vào Play Mode và mở thẳng màn đó.",
                EditorStyles.wordWrappedMiniLabel);

            if (entries.Count == 0)
            {
                EditorGUILayout.HelpBox($"Chưa có file màn nào trong {LevelFiles.LevelsFolder}.", MessageType.Info);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < entries.Count; i++) Row(i, entries[i]);
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space();
            if (GUILayout.Button(new GUIContent("Reset all progress", "Đánh dấu mọi màn là chưa thắng, menu game quay về màn 1"))
                && EditorUtility.DisplayDialog("Xóa tiến độ",
                    "Đánh dấu mọi màn là chưa thắng? Menu game sẽ quay về màn 1.", "Xóa", "Thôi"))
            {
                foreach (Entry e in entries) Progress.Forget(e.File);
            }
        }

        void Row(int index, Entry e)
        {
            bool won = Progress.IsWon(e.File);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!e.Valid))
                    if (GUILayout.Button("▶", GUILayout.Width(28))) Play(e.File.FileName);

                string label = $"Level {index + 1}  ·  {e.File.FileName}";
                if (e.Error != "") label += $"  ·  {e.Error}";
                if (!e.Valid) label += "  (error, see Console)";
                EditorGUILayout.LabelField(label);

                bool nowWon = GUILayout.Toggle(won, new GUIContent("Won", "Đánh dấu màn này đã thắng; bỏ đánh dấu để quên tiến độ"), GUILayout.Width(80));
                if (nowWon != won)
                {
                    if (nowWon) Progress.MarkWon(e.File);
                    else Progress.Forget(e.File);
                }
            }
        }

        static void Play(string fileName)
        {
            if (EditorApplication.isPlaying)
            {
                var controller = FindAnyObjectByType<GameController>();
                if (controller) controller.PlayLevelFromEditor(fileName);
                else Debug.LogError("Scene đang chạy không có GameController.");
                return;
            }

            if (EditorSceneManager.GetActiveScene().path != GameScene)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(GameScene);
            }
            // The catalog may not be updated yet if a level file was just added.
            LevelCatalogFile.Refresh();
            EditorPrefs.SetString(GameController.PlayLevelKey, fileName);
            EditorApplication.EnterPlaymode();
            GUIUtility.ExitGUI();
        }

        void OnInspectorUpdate()
        {
            // Progress changes when a level is won in Play Mode; repaint so the Won column matches.
            if (EditorApplication.isPlaying) Repaint();
        }
    }
}
