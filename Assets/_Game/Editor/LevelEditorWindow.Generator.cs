using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArrowOut.Core;
using UnityEditor;
using UnityEngine;

namespace ArrowOut.Editor
{
    /// <summary>Level generation part: settings form, presets, running the generator and picking a candidate.</summary>
    public sealed partial class LevelEditorWindow
    {
        const string SettingsKey = "ArrowOut.Generator.Settings";
        const string PresetsKey = "ArrowOut.Generator.Presets";
        const string NewSeedKey = "ArrowOut.Generator.NewSeed";

        [Serializable]
        class NamedPreset
        {
            public string name;
            public GeneratorSettings settings;
        }

        [Serializable]
        class PresetList
        {
            public List<NamedPreset> items = new List<NamedPreset>();
        }

        [NonSerialized] GeneratorSettings gen;
        [NonSerialized] List<GeneratedLevel> candidates = new List<GeneratedLevel>();
        [NonSerialized] string generateError;
        [NonSerialized] string presetName = "";
        [NonSerialized] bool showAdvanced, showLevelFields;
        readonly GridCanvas thumbCanvas = new GridCanvas();

        static GUIStyle WrappedBold => new GUIStyle(EditorStyles.boldLabel) { wordWrap = true };

        GeneratorSettings Gen => gen ?? (gen = LoadSettings());

        // ---------- Form ----------

        void GeneratorPanel()
        {
            GeneratorSettings s = Gen;
            // "Current level" always follows the level's current shape, even right after painting cells.
            if (s.shape == GeneratorSettings.Current) s.mask = (string[])level.mask?.Clone();
            List<string> problems = s.Problems();
            problems.AddRange(LockProblems(s));

            PresetRow();
            EditorGUILayout.Space(4);

            float old = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 160;
            EditorGUI.BeginChangeCheck();

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Board", "Kích thước và hình của bảng sẽ tạo"), EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("Match current level", "Lấy rộng, cao và hình của màn đang mở"), EditorStyles.miniButton))
                {
                    s.width = level.width;
                    s.height = level.height;
                    s.shape = GeneratorSettings.Current;
                    s.mask = (string[])level.mask?.Clone();
                }
            }
            s.width = IntField(new GUIContent("Width", "Số cột của bảng"), "width", s.width, problems);
            s.height = IntField(new GUIContent("Height", "Số hàng của bảng"), "height", s.height, problems);
            s.shape = Field("shape", problems, () => ShapePopup(s.shape));

            GUILayout.Label(new GUIContent("Difficulty", "Số đo độ khó mục tiêu"), EditorStyles.boldLabel);
            s.arrowCount = IntField(new GUIContent("Arrow count", "Số mũi tên cần tạo"), "arrowCount", s.arrowCount, problems);
            s.chain = IntField(new GUIContent("Longest chain", "Chuỗi chặn dài nhất mục tiêu: số lần gỡ phải làm theo thứ tự"), "chain", s.chain, problems);
            s.free = IntField(new GUIContent("Free at start", "Số mũi tên đi được ngay khi vào màn"), "free", s.free, problems);

            GUILayout.Label(new GUIContent("Arrow shape", "Độ dài, khúc gấp của mũi tên và độ kín bảng"), EditorStyles.boldLabel);
            s.minLength = IntField(new GUIContent("Min length (cells)", "Mũi tên ngắn nhất, tính bằng ô"), "minLength", s.minLength, problems);
            s.maxLength = IntField(new GUIContent("Max length (cells)", "Mũi tên dài nhất, tính bằng ô"), "maxLength", s.maxLength, problems);
            s.minBends = IntField(new GUIContent("Min bends", "Số khúc gấp tối thiểu của mỗi mũi tên"), "minBends", s.minBends, problems);
            s.fill = Field("fill", problems, () => EditorGUILayout.IntSlider(new GUIContent("Fill (%)", "Độ kín bảng. 100% là phủ kín: mọi ô đều có mũi tên"), Mathf.RoundToInt(s.fill * 100), 10, 100) / 100f);
            s.longShare = Field("longShare", problems, () => EditorGUILayout.IntSlider(new GUIContent($"Long arrows (%) ≥{s.LongLength} cells",
                $"Tỉ lệ mũi tên dài. Bảng {s.width}x{s.height} tính mũi dài từ {s.LongLength} ô (nửa cạnh ngắn, ít nhất 4). Mũi dài nhiều thì bảng đỡ rối mắt"),
                Mathf.RoundToInt(s.longShare * 100), 0, 100) / 100f);
            s.wrap = Field("wrap", problems, () => EditorGUILayout.IntSlider(new GUIContent("Wrapped arrows (%)",
                "Tỉ lệ mũi tên nằm trong lòng chữ U, C hoặc vòng xoắn của một mũi khác. Mũi bao ngoài phải gỡ trước"),
                Mathf.RoundToInt(s.wrap * 100), 0, 100) / 100f);

            showAdvanced = EditorGUILayout.Foldout(showAdvanced, new GUIContent("Run", "Seed, số phương án và giới hạn chạy của bộ sinh"), true);
            if (showAdvanced)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    s.seed = EditorGUILayout.IntField(new GUIContent("Seed", "Cùng seed và cùng số bước thử thì ra cùng kết quả"), s.seed);
                    if (GUILayout.Button(new GUIContent("New", "Seed ngẫu nhiên mới"), GUILayout.Width(40))) s.seed = NewSeed();
                }
                NewSeedEachRun = EditorGUILayout.Toggle(new GUIContent("New seed each run", "Tắt đi để bấm Generate lại ra đúng kết quả cũ"), NewSeedEachRun);
                s.candidates = IntField(new GUIContent("Candidates", "Số phương án tạo ra để chọn"), "candidates", s.candidates, problems);
                s.iterations = IntField(new GUIContent("Iterations per candidate", "Số bước thử cho mỗi phương án; nhiều hơn thì chậm hơn nhưng khớp mục tiêu hơn"), "iterations", s.iterations, problems);
                s.timeLimitSeconds = EditorGUILayout.FloatField(new GUIContent("Time limit (s)", "Giới hạn an toàn; chạm giới hạn thì kết quả không lặp lại được nữa"), s.timeLimitSeconds);
            }

            showLevelFields = EditorGUILayout.Foldout(showLevelFields, new GUIContent("Level values", "Thông số ghi vào file màn được tạo"), true);
            if (showLevelFields)
            {
                s.name = EditorGUILayout.TextField(new GUIContent("Level name", "Tên màn ghi vào file"), s.name);
                s.secondsPerArrow = Field("secondsPerArrow", problems, () => EditorGUILayout.FloatField(new GUIContent("Seconds per arrow", "Thời gian của màn = số giây này nhân số mũi tên"), s.secondsPerArrow));
                s.hearts = IntField(new GUIContent("Hearts", "Số tim"), "hearts", s.hearts, problems);
            }

            EditorGUIUtility.labelWidth = old;
            if (EditorGUI.EndChangeCheck()) SaveSettings();

            // Problems not tied to a form field (for example locked arrows) are shown here.
            foreach (string p in problems.Where(p => p.StartsWith("locked:")))
                EditorGUILayout.HelpBox(Message(p), MessageType.Error);

            EditorGUILayout.Space(6);
            int lockedCount = LockedArrows().Count;
            if (lockedCount > 0)
                EditorGUILayout.LabelField($"Giữ nguyên {lockedCount} mũi tên khóa, xếp thêm xung quanh.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUI.DisabledScope(problems.Count > 0))
                if (GUILayout.Button(new GUIContent(problems.Count > 0 ? "Fix red fields to generate" : "Generate",
                    "Chạy bộ sinh màn với thông số trên"), GUILayout.Height(28)))
                    RunGenerator();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Reset to defaults", "Đưa mọi thông số về mặc định"), EditorStyles.miniButton))
                {
                    gen = new GeneratorSettings { seed = NewSeed() };
                    SaveSettings();
                    GUI.FocusControl(null);
                }
            }

            if (!string.IsNullOrEmpty(generateError)) EditorGUILayout.HelpBox(generateError, MessageType.Error);
            CandidateList();
        }

        // The first entry is the shape of the level being edited (including painted cells), then the presets.
        // A shape taken from a "Like level" preset only shows while in use, since it cannot be picked again from the list.
        static string ShapePopup(string shape)
        {
            var options = new List<string> { "Current level" };
            var values = new List<string> { GeneratorSettings.Current };
            if (shape == GeneratorSettings.Custom)
            {
                options.Add("Sample level shape");
                values.Add(GeneratorSettings.Custom);
            }
            options.AddRange(BoardShape.KindNames);
            values.AddRange(Enum.GetNames(typeof(ShapeKind)));
            int index = Math.Max(0, values.IndexOf(shape));
            return values[EditorGUILayout.Popup(new GUIContent("Board shape", "Hình bảng sẽ tạo: theo màn đang sửa hoặc một mẫu có sẵn"), index,
                options.Select(o => new GUIContent(o)).ToArray())];
        }

        int IntField(GUIContent label, string field, int value, List<string> problems) =>
            Field(field, problems, () => EditorGUILayout.IntField(label, value));

        /// <summary>Draws one field; if a problem is tied to it, tints it red and shows the reason right below.</summary>
        T Field<T>(string field, List<string> problems, Func<T> draw)
        {
            string problem = problems.FirstOrDefault(p => p.StartsWith(field + ":"));
            Color old = GUI.backgroundColor;
            if (problem != null) GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
            T result = draw();
            GUI.backgroundColor = old;
            if (problem != null)
            {
                var style = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { normal = { textColor = new Color(1f, 0.45f, 0.45f) } };
                EditorGUILayout.LabelField(Message(problem), style);
            }
            return result;
        }

        static string Message(string problem) => problem.Substring(problem.IndexOf(':') + 1).Trim();

        // ---------- Locked arrows ----------

        List<ArrowData> LockedArrows() => (level.arrows ?? new ArrowData[0]).Where(a => lockedIds.Contains(a.id)).ToList();

        IEnumerable<string> LockProblems(GeneratorSettings s)
        {
            List<ArrowData> locked = LockedArrows();
            if (locked.Count == 0) yield break;
            if (s.width != level.width || s.height != level.height)
                yield return $"locked: Có mũi tên khóa nên bảng phải giữ kích thước {level.width}x{level.height} của màn đang sửa (bấm \"Match current level\").";
            else
            {
                BoardShape shape = s.Shape();
                List<string> outside = LevelEditing.OutsideShape(new LevelData { width = level.width, height = level.height, arrows = locked.ToArray() }, shape);
                if (outside.Count > 0)
                    yield return $"locked: Mũi tên khóa {string.Join(", ", outside)} nằm ngoài hình bảng đã chọn.";
            }
            if (locked.Count > s.arrowCount)
                yield return $"locked: Đang khóa {locked.Count} mũi tên, nhiều hơn số mũi tên cần tạo.";
        }

        // ---------- Presets ----------

        void PresetRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (EditorGUILayout.DropdownButton(new GUIContent("Presets", "Nạp nhanh bộ thông số: giống một màn có sẵn hoặc mẫu đã lưu"), FocusType.Passive))
                    PresetMenu().ShowAsContext();
                presetName = EditorGUILayout.TextField(presetName, GUILayout.MinWidth(40));
                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(presetName)))
                    if (GUILayout.Button(new GUIContent("Save preset", "Lưu bộ thông số đang có với tên bên trái"), EditorStyles.miniButton, GUILayout.Width(80)))
                        SavePreset(presetName.Trim());
            }
        }

        GenericMenu PresetMenu()
        {
            var menu = new GenericMenu();
            foreach (string file in LevelFiles.List(LevelFiles.LevelsFolder))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                menu.AddItem(new GUIContent("Like level/" + name), false, () => ApplyLevelPreset(file));
            }
            List<NamedPreset> mine = LoadPresets().items;
            if (mine.Count > 0) menu.AddSeparator("");
            foreach (NamedPreset p in mine)
            {
                NamedPreset preset = p;
                menu.AddItem(new GUIContent("Yours/" + preset.name), false, () => ApplySettings(preset.settings.Clone()));
                menu.AddItem(new GUIContent("Delete preset/" + preset.name), false, () => DeletePreset(preset.name));
            }
            return menu;
        }

        void ApplyLevelPreset(string file)
        {
            LevelData d = LevelFiles.Read(file).Data;
            if (d == null || !LevelValidator.Validate(d).IsValid)
            {
                ShowNotification(new GUIContent("Màn này đang lỗi, không lấy làm mẫu được"), 1.5);
                return;
            }
            GeneratorSettings s = GeneratorSettings.FromLevel(d);
            // Keep the current "Run" values, only take the level's metrics.
            s.seed = NewSeed();
            s.candidates = Gen.candidates;
            s.iterations = Gen.iterations;
            s.timeLimitSeconds = Gen.timeLimitSeconds;
            s.name = Gen.name;
            ApplySettings(s);
        }

        void ApplySettings(GeneratorSettings s)
        {
            gen = s;
            SaveSettings();
            GUI.FocusControl(null);
            Repaint();
        }

        void SavePreset(string name)
        {
            PresetList list = LoadPresets();
            list.items.RemoveAll(p => p.name == name);
            list.items.Add(new NamedPreset { name = name, settings = Gen.Clone() });
            EditorPrefs.SetString(PresetsKey, JsonUtility.ToJson(list));
            presetName = "";
            GUI.FocusControl(null);
            ShowNotification(new GUIContent($"Đã lưu mẫu \"{name}\""), 1.2);
        }

        void DeletePreset(string name)
        {
            PresetList list = LoadPresets();
            list.items.RemoveAll(p => p.name == name);
            EditorPrefs.SetString(PresetsKey, JsonUtility.ToJson(list));
        }

        static PresetList LoadPresets()
        {
            string json = EditorPrefs.GetString(PresetsKey, "");
            return string.IsNullOrEmpty(json) ? new PresetList() : JsonUtility.FromJson<PresetList>(json) ?? new PresetList();
        }

        static GeneratorSettings LoadSettings()
        {
            string json = EditorPrefs.GetString(SettingsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                var s = JsonUtility.FromJson<GeneratorSettings>(json);
                if (s != null) return s;
            }
            return new GeneratorSettings { seed = NewSeed() };
        }

        void SaveSettings() => EditorPrefs.SetString(SettingsKey, JsonUtility.ToJson(Gen));

        static bool NewSeedEachRun
        {
            get => EditorPrefs.GetBool(NewSeedKey, true);
            set => EditorPrefs.SetBool(NewSeedKey, value);
        }

        static int NewSeed() => UnityEngine.Random.Range(1, 1000000);

        // ---------- Run and pick a candidate ----------

        void RunGenerator()
        {
            GeneratorSettings s = Gen;
            if (NewSeedEachRun)
            {
                s.seed = NewSeed();
                SaveSettings();
            }
            generateError = null;
            try
            {
                candidates = LevelGenerator.Generate(s, LockedArrows(), ColorNames, f =>
                    !EditorUtility.DisplayCancelableProgressBar("Tạo màn", $"Đang tìm bố cục… {f:P0} (seed {s.seed})", f));
                if (candidates.Count == 0) generateError = "Không tìm được bố cục nào. Thử giảm số mũi tên hoặc độ kín bảng.";
            }
            catch (ArgumentException e)
            {
                generateError = e.Message;
                candidates = new List<GeneratedLevel>();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            GUIUtility.ExitGUI(); // the progress bar breaks this draw's layout; redraw from scratch
        }

        void CandidateList()
        {
            if (candidates == null || candidates.Count == 0) return;
            EditorGUILayout.Space(8);
            GUILayout.Label(new GUIContent($"Candidates (seed {Gen.seed})", "Nhấn vào một phương án để nạp vào bảng"), WrappedBold);

            const int perRow = 2;
            float size = (SideWidth - 16 - 8) / perRow;
            for (int i = 0; i < candidates.Count; i += perRow)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int j = i; j < Math.Min(i + perRow, candidates.Count); j++)
                        CandidateCell(candidates[j], size);
                }
            }
        }

        void CandidateCell(GeneratedLevel g, float size)
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(size)))
            {
                Rect r = GUILayoutUtility.GetRect(size, size * 1.1f);
                if (GUI.Button(r, GUIContent.none)) LoadCandidate(g);
                thumbCanvas.DrawThumbnail(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), g.Level);
                string diff = g.Score <= 0 ? "exact match" : $"off by {g.Score:0.##}";
                EditorGUILayout.LabelField(new GUIContent($"{g.ArrowCount} arrows · chain {g.Chain} · free {g.Free}\nfill {g.Fill:P0} · long {g.Look.Long} · wrapped {g.Look.Wrapped}\n{diff}",
                    "Số đo thật của phương án: số mũi tên, chuỗi chặn dài nhất, số đi được ngay, độ kín bảng, số mũi dài, số mũi bị bao, độ lệch so với mục tiêu"),
                    EditorStyles.wordWrappedMiniLabel, GUILayout.Width(size));
            }
        }

        void LoadCandidate(GeneratedLevel g)
        {
            Undo.RecordObject(this, "Load generated candidate");
            level = JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(g.Level)); // a copy, so editing does not touch the candidate
            path = ""; // new level: Save asks for a name instead of overwriting the open file
            selected = null;
            tool = Tool.Select;
            GUI.FocusControl(null);
            ShowNotification(new GUIContent("Đã nạp phương án. Sửa tay rồi bấm Save As…"), 1.5);
        }
    }
}
