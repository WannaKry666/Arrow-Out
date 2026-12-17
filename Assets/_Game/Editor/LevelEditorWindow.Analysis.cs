using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ArrowOut.Core;
using ArrowOut.Data;
using ArrowOut.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ArrowOut.Editor
{
    /// <summary>Analysis part of the level editor: overlays, the "Solve order" slider, the level comparison table and the Play Test button.</summary>
    public sealed partial class LevelEditorWindow
    {
        const string GameScene = "Assets/_Game/Scenes/Game.unity";
        const string PlayTestFile = "Temp/ArrowOut/playtest.json";

        [SerializeField] bool showFree = true;
        [SerializeField] bool showBlockers = true;
        [SerializeField] bool showCompare = true;

        // Step shown on the "Solve order" slider; 0 is the starting board. Resets to 0 whenever the level changes.
        [System.NonSerialized] int solveStep;
        [System.NonSerialized] string stepKey;
        [System.NonSerialized] GridCanvas.Overlay overlay = new GridCanvas.Overlay();

        bool Viewing => solveStep > 0;

        void OverlayToggles()
        {
            showFree = GUILayout.Toggle(showFree, new GUIContent("Free", "Viền đen trắng cho mũi tên gỡ được ngay"),
                GUILayout.Height(22));
            GUILayout.Space(6);
            showBlockers = GUILayout.Toggle(showBlockers, new GUIContent("Blockers", "Đường đỏ từ đầu mũi tên tới cái chặn nó"),
                GUILayout.Height(22));
        }

        /// <summary>Overlays for this draw, from the toggles and the step being viewed.</summary>
        GridCanvas.Overlay CurrentOverlay(List<Arrow> sequence)
        {
            overlay.Free = showFree;
            overlay.Blockers = showBlockers;
            overlay.Hidden.Clear();
            overlay.Next = null;
            if (sequence == null) return overlay;
            foreach (Arrow a in sequence.Take(solveStep)) overlay.Hidden.Add(a.Id);
            if (Viewing && solveStep < sequence.Count) overlay.Next = sequence[solveStep].Id;
            return overlay;
        }

        /// <summary>Solve order of the level being edited; null if the level still has errors.</summary>
        List<Arrow> SolveSequence()
        {
            LevelReport r = Report;
            if (reportKey != stepKey)
            {
                stepKey = reportKey;
                solveStep = 0;
            }
            if (!r.IsValid) { solveStep = 0; return null; }
            List<Arrow> sequence = r.Order.Sequence.ToList();
            solveStep = Mathf.Clamp(solveStep, 0, sequence.Count);
            return sequence;
        }

        void SolveSlider(List<Arrow> sequence)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Solve order", "Kéo để xem bảng sau từng lần gỡ mũi tên, theo đúng thứ tự gỡ"), GUILayout.Width(72));
                using (new EditorGUI.DisabledScope(sequence == null))
                {
                    int count = sequence?.Count ?? 0;
                    if (GUILayout.Button("◀", GUILayout.Width(26))) solveStep = Mathf.Max(0, solveStep - 1);
                    solveStep = EditorGUILayout.IntSlider(solveStep, 0, Mathf.Max(1, count));
                    if (GUILayout.Button("▶", GUILayout.Width(26))) solveStep = Mathf.Min(count, solveStep + 1);
                }
            }

            string text;
            if (sequence == null) text = "Màn còn lỗi nên chưa có thứ tự gỡ.";
            else if (!Viewing) text = "Bảng đầu màn. Kéo thanh để xem bảng sau từng lần gỡ.";
            else if (solveStep >= sequence.Count) text = $"Đã gỡ hết {sequence.Count} mũi tên. Kéo về 0 để sửa bảng.";
            else
            {
                Arrow next = sequence[solveStep];
                text = $"Đã gỡ {solveStep}/{sequence.Count}. Tiếp theo: {next.Id} (lượt {Report.Order.RoundOf(next)}, có bóng xám). Kéo về 0 để sửa bảng.";
            }
            EditorGUILayout.LabelField(text, EditorStyles.centeredGreyMiniLabel);
        }

        // ---------- Comparison table ----------

        struct LevelStats
        {
            public bool Valid;
            public int Arrows, Chain, Free;
            public float SecondsPerArrow, LongShare, WrapShare;
        }

        static LevelStats StatsOf(LevelData d)
        {
            if (d == null) return default;
            LevelReport r = LevelValidator.Validate(d);
            if (!r.IsValid) return default;
            LayoutLook look = ArrowLayout.Measure(d);
            return new LevelStats
            {
                Valid = true, Arrows = r.ArrowCount, Chain = r.LongestChain, Free = r.InitiallyFree,
                SecondsPerArrow = r.ArrowCount > 0 ? d.timeLimit / r.ArrowCount : 0,
                LongShare = look.LongShare, WrapShare = look.WrapShare,
            };
        }

        // Six number columns have to fit the side panel next to the level name.
        const float LevelColumn = 56, NumberColumn = 32;

        void CompareTable()
        {
            showCompare = EditorGUILayout.Foldout(showCompare, new GUIContent("Compare levels", "So sánh số đo độ khó của màn đang sửa với các màn đã có"), true, EditorStyles.foldoutHeader);
            if (!showCompare) return;

            var rows = levelFiles.Select(f => (name: Path.GetFileNameWithoutExtension(f.Path),
                stats: f.Path == path ? StatsOf(level) : f.Stats, current: f.Path == path)).ToList();
            if (IsNew || !LevelFiles.IsInLevels(path))
                rows.Add((IsNew ? "(editing)" : Path.GetFileNameWithoutExtension(path), StatsOf(level), true));

            var head = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleRight };
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Level", "Tên file màn"), EditorStyles.miniBoldLabel, GUILayout.Width(LevelColumn));
                foreach (GUIContent h in new[]
                {
                    new GUIContent("Arrows", "Số mũi tên"),
                    new GUIContent("Chain", "Chuỗi chặn dài nhất: số lần gỡ phải làm theo thứ tự"),
                    new GUIContent("Free", "Số mũi tên đi được ngay khi vào màn"),
                    new GUIContent("s/arrow", "Số giây mỗi mũi tên: thời gian của màn chia cho số mũi tên"),
                    new GUIContent("Long", "Tỉ lệ mũi tên dài (từ nửa cạnh ngắn của bảng, ít nhất 4 ô)"),
                    new GUIContent("Wrap", "Tỉ lệ mũi tên nằm trong lòng chữ U, C hoặc vòng xoắn của mũi khác"),
                })
                    GUILayout.Label(h, head, GUILayout.Width(NumberColumn));
            }

            int previousChain = 0;
            foreach (var row in rows)
            {
                var style = new GUIStyle(row.current ? EditorStyles.miniBoldLabel : EditorStyles.miniLabel)
                    { alignment = TextAnchor.MiddleRight };
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label((row.current ? "▸ " : "") + row.name,
                        row.current ? EditorStyles.miniBoldLabel : EditorStyles.miniLabel, GUILayout.Width(LevelColumn));
                    if (!row.stats.Valid)
                    {
                        GUILayout.Label(new GUIContent("has errors", "Màn còn lỗi nên chưa đo được"), style, GUILayout.Width(NumberColumn * 6 + 20));
                        continue;
                    }
                    // A chain shorter than the previous level is shown in red: difficulty is dropping.
                    var chainStyle = new GUIStyle(style);
                    if (row.stats.Chain < previousChain) chainStyle.normal.textColor = new Color(0.9f, 0.3f, 0.3f);
                    GUILayout.Label(row.stats.Arrows.ToString(), style, GUILayout.Width(NumberColumn));
                    GUILayout.Label(row.stats.Chain.ToString(), chainStyle, GUILayout.Width(NumberColumn));
                    GUILayout.Label(row.stats.Free.ToString(), style, GUILayout.Width(NumberColumn));
                    GUILayout.Label(row.stats.SecondsPerArrow.ToString("0.0"), style, GUILayout.Width(NumberColumn));
                    GUILayout.Label(row.stats.LongShare.ToString("P0"), style, GUILayout.Width(NumberColumn));
                    GUILayout.Label(row.stats.WrapShare.ToString("P0"), style, GUILayout.Width(NumberColumn));
                    previousChain = row.stats.Chain;
                }
            }
            EditorGUILayout.LabelField("Chuỗi chặn tô đỏ là ngắn hơn màn liền trước.", EditorStyles.wordWrappedMiniLabel);
        }

        // ---------- Play test ----------

        void PlayTestButton()
        {
            if (EditorApplication.isPlaying)
            {
                if (GUILayout.Button(new GUIContent("■ Stop play test", "Thoát Play Mode, quay về sửa màn"), GUILayout.Height(26))) EditorApplication.ExitPlaymode();
                return;
            }
            bool valid = Report.IsValid;
            using (new EditorGUI.DisabledScope(!valid))
                if (GUILayout.Button(new GUIContent(valid ? "▶ Play test" : "▶ Play test (level has errors)",
                        "Vào Play Mode và mở thẳng màn đang sửa, không cần lưu"), GUILayout.Height(26)))
                    PlayTest();
        }

        /// <summary>Writes the level to a temp file outside Assets so GameController opens it directly on entering Play Mode.</summary>
        void PlayTest()
        {
            if (EditorSceneManager.GetActiveScene().path != GameScene)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(GameScene);
            }
            string file = Path.GetFullPath(PlayTestFile);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, LevelWriter.ToJson(level), new UTF8Encoding(false));
            EditorPrefs.SetString(GameController.PlayTestKey, file);
            EditorApplication.EnterPlaymode();
            GUIUtility.ExitGUI();
        }
    }
}
