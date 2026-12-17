using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArrowOut.Core;
using ArrowOut.Data;
using ArrowOut.Game;
using UnityEditor;
using UnityEngine;

namespace ArrowOut.Editor
{
    /// <summary>
    /// Level editor: open level files, view the board, edit settings, validate on every edit, and save.
    /// The level being edited is a field of the window itself, so Unity Undo and code reloads both keep it.
    /// </summary>
    public sealed partial class LevelEditorWindow : EditorWindow
    {
        const float SideWidth = 300;
        const int MinSize = 2, MaxSize = 20;

        [SerializeField] LevelData level;
        [SerializeField] string path;       // empty: a new level not saved yet
        [SerializeField] string savedJson;  // content when last opened or saved, to tell whether it was edited
        [SerializeField] int rightTab;

        readonly GridCanvas canvas = new GridCanvas();
        Vector2 leftScroll, rightScroll;
        List<FileEntry> levelFiles = new List<FileEntry>(), draftFiles = new List<FileEntry>();

        // Unity keeps private fields across code reloads, but not LevelReport; drop both to recompute.
        [System.NonSerialized] string reportKey;
        [System.NonSerialized] LevelReport report;

        struct FileEntry
        {
            public string Path;
            public bool Valid;
            public LevelStats Stats;
        }

        [MenuItem("Arrow Out/Level Editor")]
        static void Open() => GetWindow<LevelEditorWindow>("Level Editor");

        void OnEnable()
        {
            minSize = new Vector2(980, 560);
            wantsMouseMove = true;
            saveChangesMessage = "Màn đang sửa chưa được lưu.";
            if (level == null) StartNew();
            RefreshFiles();
            Undo.undoRedoPerformed += Repaint;
        }

        void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        void OnFocus() => RefreshFiles();

        bool Dirty => LevelWriter.ToJson(level) != savedJson;

        // Unity stores a null string as "" on Undo or code reload, so check both.
        bool IsNew => string.IsNullOrEmpty(path);

        LevelReport Report
        {
            get
            {
                string key = LevelWriter.ToJson(level);
                if (report == null || key != reportKey)
                {
                    reportKey = key;
                    report = LevelValidator.Validate(level);
                }
                return report;
            }
        }

        void OnGUI()
        {
            hasUnsavedChanges = Dirty;
            titleContent = new GUIContent((hasUnsavedChanges ? "* " : "") + "Level Editor");
            HandleShortcuts();

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(SideWidth)))
                using (var scroll = new EditorGUILayout.ScrollViewScope(leftScroll, GUIStyle.none, GUI.skin.verticalScrollbar))
                {
                    leftScroll = scroll.scrollPosition;
                    FilePanel();
                    EditorGUILayout.Space(8);
                    SettingsPanel();
                }

                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true)))
                    BoardPanel();

                using (new EditorGUILayout.VerticalScope(GUILayout.Width(SideWidth)))
                using (var scroll = new EditorGUILayout.ScrollViewScope(rightScroll, GUIStyle.none, GUI.skin.verticalScrollbar))
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(SideWidth - 16)))
                {
                    rightScroll = scroll.scrollPosition;
                    RightPanel();
                }
            }

            if (Event.current.type == EventType.MouseMove) Repaint();
        }

        // ---------- Left column: files ----------

        void FilePanel()
        {
            EditorGUILayout.LabelField(IsNew ? "(new level, unsaved)" : path, EditorStyles.miniBoldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("New", "Tạo màn mới trống"))) { if (ConfirmLeave()) StartNew(); }
                if (GUILayout.Button(new GUIContent("Save", "Lưu đè file đang mở; màn mới thì hỏi tên file"))) Save();
                if (GUILayout.Button(new GUIContent("Save As…", "Lưu thành file màn mới trong thư mục Levels"))) SaveAs();
            }
            if (GUILayout.Button(new GUIContent("Save Draft…", "Lưu bản nháp ngoài thư mục Levels, game không nạp; lưu được cả màn còn lỗi"))) SaveDraft();

            FileList(new GUIContent("Levels", "Các màn trong game. ✓ hợp lệ, ✗ còn lỗi"), levelFiles);
            if (draftFiles.Count > 0) FileList(new GUIContent("Drafts", "Bản nháp, game không nạp"), draftFiles);
        }

        void FileList(GUIContent title, List<FileEntry> files)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            foreach (FileEntry f in files)
            {
                bool current = f.Path == path;
                string label = (f.Valid ? "✓  " : "✗  ") + Path.GetFileNameWithoutExtension(f.Path);
                var style = new GUIStyle(current ? EditorStyles.toolbarButton : EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = current ? FontStyle.Bold : FontStyle.Normal,
                    normal = { textColor = f.Valid ? EditorStyles.label.normal.textColor : new Color(0.9f, 0.3f, 0.3f) }
                };
                if (GUILayout.Button(label, style) && !current && ConfirmLeave()) Load(f.Path);
            }
        }

        // ---------- Left column: settings ----------

        void SettingsPanel()
        {
            EditorGUILayout.LabelField("Level settings", EditorStyles.boldLabel);
            float old = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 90;

            EditorGUI.BeginChangeCheck();
            string name = EditorGUILayout.TextField(new GUIContent("Name", "Tên màn, hiện trong game cạnh số màn"), level.name);
            int w = EditorGUILayout.DelayedIntField(new GUIContent("Width", "Số cột của bảng"), level.width);
            int h = EditorGUILayout.DelayedIntField(new GUIContent("Height", "Số hàng của bảng"), level.height);
            ShapeRow();
            float time;
            using (new EditorGUILayout.HorizontalScope())
            {
                time = EditorGUILayout.FloatField(new GUIContent("Time (s)", "Thời gian của màn, tính bằng giây"), level.timeLimit);
                if (GUILayout.Button(new GUIContent("Suggest", "Lấy số giây mỗi mũi tên trung bình của các màn hiện có"),
                        GUILayout.Width(60)))
                    time = SuggestTime(time);
            }
            int hearts = EditorGUILayout.IntField(new GUIContent("Hearts", "Số tim: nhấn vào mũi tên bị chặn mất 1 tim"), level.hearts);
            int gold = GoldRow();
            string tip = EditorGUILayout.TextField(new GUIContent("Tip", "Lời nhắc hiện trên bảng, có thể bỏ trống"), level.tip);
            bool guide = EditorGUILayout.Toggle(new GUIContent("Guide hand", "Bàn tay chỉ vào vài mũi tên đầu"), level.guide);
            EditorGUIUtility.labelWidth = old;
            if (!EditorGUI.EndChangeCheck()) return;

            w = Mathf.Clamp(w, MinSize, MaxSize);
            h = Mathf.Clamp(h, MinSize, MaxSize);
            if ((w != level.width || h != level.height) && !ConfirmResize(w, h))
            {
                w = level.width;
                h = level.height;
            }

            Undo.RecordObject(this, "Edit level settings");
            level.name = name;
            LevelEditing.Resize(level, w, h);
            level.timeLimit = time;
            level.hearts = hearts;
            level.gold = gold;
            level.tip = tip;
            level.guide = guide;
        }

        /// <summary>Gold for the first win. Unticked means the file has no gold field and the default in GameConfig is used.</summary>
        int GoldRow()
        {
            bool own = level.gold != LevelData.NoGold;
            int fallback = GameConfig.Current.defaultLevelGold;
            using (new EditorGUILayout.HorizontalScope())
            {
                own = EditorGUILayout.Toggle(new GUIContent("Gold", "Vàng thưởng khi thắng màn này lần đầu. Bỏ chọn thì lấy số mặc định trong GameConfig"), own);
                using (new EditorGUI.DisabledScope(!own))
                {
                    int shown = EditorGUILayout.IntField(own ? level.gold : fallback);
                    return own ? Mathf.Max(0, shown) : LevelData.NoGold;
                }
            }
        }

        void ShapeRow()
        {
            BoardShape shape = BoardShape.Of(level);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(new GUIContent("Shape", "Ô nào thuộc bảng. Dùng công cụ Shape (S) để sửa từng ô."));
                if (EditorGUILayout.DropdownButton(new GUIContent(shape.IsFull ? "Rectangle" : $"{shape.Count}/{level.width * level.height} cells",
                        "Chọn mẫu hình bảng"), FocusType.Passive))
                {
                    var menu = new GenericMenu();
                    foreach (ShapeKind kind in System.Enum.GetValues(typeof(ShapeKind)))
                    {
                        ShapeKind k = kind;
                        menu.AddItem(new GUIContent(BoardShape.KindNames[(int)k]), false, () => ApplyShape(k));
                    }
                    menu.ShowAsContext();
                }
            }
        }

        void ApplyShape(ShapeKind kind)
        {
            BoardShape shape = BoardShape.Preset(kind, level.width, level.height);
            if (shape.Count == 0)
            {
                ShowNotification(new GUIContent($"Bảng {level.width}x{level.height} quá nhỏ cho hình này"), 1.5);
                return;
            }
            List<string> cut = LevelEditing.OutsideShape(level, shape);
            if (cut.Count > 0 && !EditorUtility.DisplayDialog("Đổi hình bảng",
                    $"Hình {BoardShape.KindNames[(int)kind]} sẽ bỏ {cut.Count} mũi tên nằm ngoài: {string.Join(", ", cut)}.", "Bỏ và đổi", "Thôi"))
                return;
            Undo.RecordObject(this, "Change board shape");
            LevelEditing.SetShape(level, shape);
            if (cut.Contains(selected)) selected = null;
            lockedIds.RemoveAll(cut.Contains);
            Repaint();
        }

        bool ConfirmResize(int w, int h)
        {
            List<string> cut = LevelEditing.OutsideAfterResize(level, w, h);
            return cut.Count == 0 || EditorUtility.DisplayDialog("Đổi kích thước bảng",
                $"Bảng {w}x{h} sẽ bỏ {cut.Count} mũi tên nằm ngoài: {string.Join(", ", cut)}.", "Bỏ và đổi", "Thôi");
        }

        float SuggestTime(float current)
        {
            int count = level.arrows?.Length ?? 0;
            float perArrow = LevelFiles.AverageSecondsPerArrow();
            if (count == 0 || perArrow <= 0) return current;
            return Mathf.Max(5, Mathf.Round(count * perArrow / 5) * 5); // round to 5 seconds
        }

        // ---------- Center: board ----------

        string ArrowLabel(Cell c)
        {
            ArrowData a = LevelEditing.ArrowAt(level, c);
            return a == null || overlay.Hidden.Contains(a.id) ? "" : $" · {a.id} · {a.path} · {a.color}";
        }

        // ---------- Right column: checks ----------

        void RightPanel()
        {
            PlayTestButton();
            EditorGUILayout.Space(4);
            rightTab = GUILayout.Toolbar(rightTab, new[]
            {
                new GUIContent("Check", "Kiểm tra màn đang sửa: lỗi, số đo độ khó, so sánh với các màn khác"),
                new GUIContent("Generate", "Tạo màn tự động theo thông số"),
            });
            EditorGUILayout.Space(4);
            if (rightTab == 1) GeneratorPanel();
            else ReportPanel();
        }

        void ReportPanel()
        {
            SelectionPanel();
            LevelReport r = Report;
            EditorGUILayout.LabelField("Check", EditorStyles.boldLabel);
            if (r.IsValid)
            {
                EditorGUILayout.HelpBox("Hợp lệ, giải được.", MessageType.Info);
                Stat(new GUIContent("Arrows", "Số mũi tên trong màn"), r.ArrowCount.ToString());
                Stat(new GUIContent("Longest chain", "Chuỗi chặn dài nhất: số lần gỡ phải làm theo thứ tự"), r.LongestChain.ToString());
                Stat(new GUIContent("Free at start", "Số mũi tên đi được ngay khi vào màn"), r.InitiallyFree.ToString());
                Stat(new GUIContent("Seconds per arrow", "Thời gian của màn chia cho số mũi tên"), (level.timeLimit / r.ArrowCount).ToString("0.0"));
                LayoutLook look = ArrowLayout.Measure(level);
                Stat(new GUIContent($"Long arrows (≥{ArrowLayout.LongLength(level.width, level.height)} cells)",
                    "Mũi tên dài từ nửa cạnh ngắn của bảng trở lên (ít nhất 4 ô). Nên chiếm khoảng 70%"), $"{look.Long}/{look.Count} ({look.LongShare:P0})");
                Stat(new GUIContent("Wrapped arrows", "Mũi tên nằm trong lòng chữ U, C hoặc vòng xoắn của mũi khác"), $"{look.Wrapped}/{look.Count} ({look.WrapShare:P0})");
            }
            else
            {
                foreach (string e in r.Errors) EditorGUILayout.HelpBox(e, MessageType.Error);
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Số trên mũi tên là lượt sớm nhất gỡ được nó. ✗ là mũi tên bị kẹt; ô đỏ là chỗ chồng lên nhau. " +
                                       "Viền đen trắng: đi được ngay. Đường đỏ: từ đầu mũi tên tới cái chặn nó.",
                EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(8);
            CompareTable();
        }

        static void Stat(GUIContent label, string value)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label);
                EditorGUILayout.LabelField(value, EditorStyles.boldLabel, GUILayout.Width(50));
            }
        }

        // ---------- Open, save ----------

        void StartNew()
        {
            level = LevelFiles.NewLevel();
            path = null;
            selected = null;
            lockedIds.Clear();
            savedJson = LevelWriter.ToJson(level);
            Undo.ClearUndo(this);
        }

        void Load(string file)
        {
            LevelFile f = LevelFiles.Read(file);
            if (f.Data == null)
            {
                EditorUtility.DisplayDialog("Không mở được", $"{file}: {f.ReadError}", "OK");
                return;
            }
            level = f.Data;
            path = file;
            selected = null;
            lockedIds.Clear();
            savedJson = LevelWriter.ToJson(level);
            Undo.ClearUndo(this);
            GUI.FocusControl(null);
        }

        /// <summary>Asks to save if there are changes. Returns false if the user wants to stay.</summary>
        bool ConfirmLeave()
        {
            if (!Dirty) return true;
            switch (EditorUtility.DisplayDialogComplex("Màn chưa lưu", "Lưu thay đổi trước khi rời màn này?", "Lưu", "Hủy", "Bỏ thay đổi"))
            {
                case 0: return Save();
                case 2: return true;
                default: return false;
            }
        }

        bool Save()
        {
            if (IsNew) return SaveAs();
            if (LevelFiles.IsInLevels(path) && !Report.IsValid)
            {
                if (EditorUtility.DisplayDialog("Màn còn lỗi",
                        "Game nạp mọi file trong thư mục Levels, nên màn còn lỗi không được lưu vào đó. Lưu thành bản nháp?",
                        "Lưu nháp", "Thôi"))
                    return SaveDraft();
                return false;
            }
            WriteTo(path);
            return true;
        }

        bool SaveAs()
        {
            if (!Report.IsValid) return SaveDraft();
            string target = EditorUtility.SaveFilePanelInProject("Lưu màn", LevelFiles.NextLevelName(), "json",
                "Chọn tên file màn", LevelFiles.LevelsFolder);
            if (string.IsNullOrEmpty(target)) return false;
            WriteTo(target);
            return true;
        }

        bool SaveDraft()
        {
            string target = EditorUtility.SaveFilePanelInProject("Lưu nháp",
                IsNew ? "nhap" : Path.GetFileNameWithoutExtension(path), "json",
                "Bản nháp nằm ngoài thư mục Levels nên game không nạp", LevelFiles.DraftsFolder);
            if (string.IsNullOrEmpty(target)) return false;
            if (LevelFiles.IsInLevels(target) && !Report.IsValid)
            {
                EditorUtility.DisplayDialog("Màn còn lỗi", "Không lưu màn còn lỗi vào thư mục Levels.", "OK");
                return false;
            }
            WriteTo(target);
            return true;
        }

        void WriteTo(string target)
        {
            string json = LevelWriter.ToJson(level);
            LevelFiles.Write(target, json);
            path = target;
            savedJson = json;
            RefreshFiles();
        }

        public override void SaveChanges()
        {
            if (Save()) base.SaveChanges();
        }

        void RefreshFiles()
        {
            levelFiles = Entries(LevelFiles.LevelsFolder);
            draftFiles = Entries(LevelFiles.DraftsFolder);
        }

        static List<FileEntry> Entries(string folder) =>
            LevelFiles.List(folder).Select(p =>
            {
                LevelStats stats = StatsOf(LevelFiles.Read(p).Data);
                return new FileEntry { Path = p, Valid = stats.Valid, Stats = stats };
            }).ToList();
    }
}
