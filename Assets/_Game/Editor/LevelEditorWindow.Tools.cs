using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using ArrowOut.Game;
using UnityEditor;
using UnityEngine;

namespace ArrowOut.Editor
{
    /// <summary>Manual editing part of the level editor: tools, mouse, shortcuts and the selected arrow panel.</summary>
    public sealed partial class LevelEditorWindow
    {
        enum Tool { Draw, Select, Erase, Paint }

        enum DragKind { None, Sketch, Head, Tail, Move, Erase, Paint }

        static readonly GUIContent[] ToolNames =
        {
            new GUIContent("Draw (B)", "Vẽ mũi tên mới: kéo trên ô trống, thả chuột ở ô đầu"),
            new GUIContent("Select (V)", "Chọn mũi tên để kéo dài, thu ngắn, dời, đảo hướng, khóa"),
            new GUIContent("Erase (E)", "Nhấn hoặc kéo qua mũi tên để xóa"),
            new GUIContent("Shape (S)", "Tô hình bảng: thêm hoặc bỏ từng ô"),
        };

        static readonly string[] ToolHints =
        {
            "Kéo trên ô trống để vẽ mũi tên, thả chuột ở ô đầu. Kéo ngược lại để bỏ bớt.",
            "Nhấn để chọn. Kéo ô đầu hoặc đuôi để kéo dài, thu ngắn; kéo thân để dời. Phím mũi tên dời, R đảo hướng, L khóa, Delete xóa.",
            "Nhấn hoặc kéo qua mũi tên để xóa.",
            "Kéo trên ô trống (gạch chéo) để thêm vào bảng, trên ô của bảng để bỏ ra. Ô đang có mũi tên không bỏ được. Mẫu hình: nút \"Shape\" ở cột trái."
        };

        [SerializeField] Tool tool = Tool.Draw;

        // Arrows kept as-is during generation. Not written to the level file.
        [SerializeField] List<string> lockedIds = new List<string>();
        [SerializeField] string selected;

        [System.NonSerialized] DragKind drag;
        [System.NonSerialized] List<Cell> sketch;
        [System.NonSerialized] Cell moveAnchor;
        [System.NonSerialized] bool paintInside;   // whether the paint stroke adds cells (true) or removes them (false)
        [System.NonSerialized] Cell paintLast;
        [System.NonSerialized] int undoGroup;

        ArrowData Selected => string.IsNullOrEmpty(selected) ? null : level.arrows?.FirstOrDefault(a => a.id == selected);

        static List<string> ColorNames
        {
            get
            {
                GameConfig config = GameConfig.Current;
                return config != null ? config.arrowColors.Select(c => c.name).ToList() : new List<string>();
            }
        }

        // ---------- Board ----------

        void BoardPanel()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                tool = (Tool)GUILayout.Toolbar((int)tool, ToolNames, GUILayout.Height(22));
                GUILayout.Space(12);
                if (GUILayout.Button(new GUIContent("↶", "Undo (Ctrl+Z)"), GUILayout.Width(30), GUILayout.Height(22))) Undo.PerformUndo();
                if (GUILayout.Button(new GUIContent("↷", "Redo (Ctrl+Y)"), GUILayout.Width(30), GUILayout.Height(22))) Undo.PerformRedo();
                GUILayout.FlexibleSpace();
                OverlayToggles();
            }
            // Fixed height so switching tools does not make the board jump.
            string hint = Viewing ? "Đang xem thứ tự gỡ nên bảng chỉ để xem. Kéo thanh \"Solve order\" về 0 để sửa." : ToolHints[(int)tool];
            EditorGUILayout.LabelField(hint, EditorStyles.wordWrappedMiniLabel, GUILayout.Height(30));
            List<Arrow> sequence = SolveSequence();

            Rect area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            Color sketchColor = sketch != null && sketch.Count > 0
                ? GridCanvas.ColorOf(LevelEditing.PickColor(level, sketch, ColorNames))
                : Color.gray;
            canvas.Draw(area, level, Report, Selected?.id, sketch, sketchColor, lockedIds, false, CurrentOverlay(sequence));
            if (!Viewing) BoardInput(area);
            SolveSlider(sequence);

            string hover = canvas.Hover is Cell c ? $"Cell ({c.X},{c.Y})" + ArrowLabel(c) : " ";
            EditorGUILayout.LabelField(hover, EditorStyles.centeredGreyMiniLabel);
        }

        void BoardInput(Rect area)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, area);
            Event e = Event.current;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !(canvas.CellAt(e.mousePosition) is Cell down)) break;
                    GUIUtility.hotControl = id;
                    GUI.FocusControl(null);
                    Undo.IncrementCurrentGroup();
                    undoGroup = Undo.GetCurrentGroup();
                    BeginDrag(down);
                    e.Use();
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != id) break;
                    if (drag == DragKind.Paint)
                    {
                        // Leaving the frame stops painting instead of piling onto the edge cell.
                        if (canvas.CellAt(e.mousePosition) is Cell over) PaintTo(over);
                        e.Use();
                        break;
                    }
                    ContinueDrag(canvas.CellAtClamped(e.mousePosition));
                    e.Use();
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl != id) break;
                    GUIUtility.hotControl = 0;
                    EndDrag();
                    e.Use();
                    break;
            }
        }

        void BeginDrag(Cell c)
        {
            ArrowData hit = LevelEditing.ArrowAt(level, c);
            drag = DragKind.None;
            switch (tool)
            {
                case Tool.Erase:
                    drag = DragKind.Erase;
                    EraseAt(c);
                    break;
                case Tool.Paint:
                    drag = DragKind.Paint;
                    paintInside = !LevelEditing.Inside(level, c);
                    paintLast = c;
                    PaintCell(c);
                    break;
                case Tool.Draw when hit == null:
                    sketch = new List<Cell> { c };
                    drag = DragKind.Sketch;
                    break;
                default:
                    selected = hit?.id;
                    if (hit != null) GrabArrow(hit, c);
                    break;
            }
            Repaint();
        }

        void GrabArrow(ArrowData a, Cell c)
        {
            List<Cell> cells = LevelEditing.Cells(a);
            if (cells == null) return;
            if (c.Equals(cells[cells.Count - 1])) drag = DragKind.Head;
            else if (c.Equals(cells[0])) drag = DragKind.Tail;
            else
            {
                drag = DragKind.Move;
                moveAnchor = c;
            }
        }

        void ContinueDrag(Cell c)
        {
            switch (drag)
            {
                case DragKind.Sketch:
                    LevelEditing.ExtendSketch(level, sketch, c);
                    break;
                case DragKind.Head:
                case DragKind.Tail:
                    Undo.RecordObject(this, "Resize arrow");
                    LevelEditing.DragEnd(level, selected, drag == DragKind.Head, c);
                    break;
                case DragKind.Move:
                    Undo.RecordObject(this, "Move arrow");
                    moveAnchor = LevelEditing.DragMove(level, selected, moveAnchor, c);
                    break;
                case DragKind.Erase:
                    EraseAt(c);
                    break;
            }
            Repaint();
        }

        void EndDrag()
        {
            if (drag == DragKind.Sketch && sketch != null && sketch.Count >= 2)
            {
                Undo.RecordObject(this, "Draw arrow");
                ArrowData a = LevelEditing.Add(level, sketch, LevelEditing.PickColor(level, sketch, ColorNames));
                if (a != null) selected = a.id;
            }
            sketch = null;
            drag = DragKind.None;
            Undo.CollapseUndoOperations(undoGroup);
            Repaint();
        }

        // A fast drag skips several cells: paint the cells in between too.
        void PaintTo(Cell target)
        {
            for (int guard = 0; guard < 400; guard++)
            {
                if (!(LevelEditing.Toward(paintLast, target) is Dir dir)) break;
                paintLast = paintLast.Step(dir);
                PaintCell(paintLast);
            }
            Repaint();
        }

        void PaintCell(Cell c)
        {
            if (LevelEditing.Inside(level, c) == paintInside) return;
            Undo.RecordObject(this, paintInside ? "Add cell to board" : "Remove cell from board");
            if (!LevelEditing.PaintCell(level, c, paintInside) && !paintInside)
                ShowNotification(new GUIContent("Ô có mũi tên hoặc là ô cuối cùng nên không bỏ được"), 1);
        }

        void EraseAt(Cell c)
        {
            ArrowData hit = LevelEditing.ArrowAt(level, c);
            if (hit == null) return;
            Undo.RecordObject(this, "Delete arrow");
            LevelEditing.Remove(level, hit.id);
            if (selected == hit.id) selected = null;
        }

        // ---------- Shortcuts ----------

        void HandleShortcuts()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown || EditorGUIUtility.editingTextField) return;
            if (e.control || e.command || e.alt) return; // leave Ctrl+Z, Ctrl+Y to Unity

            bool used = true;
            switch (e.keyCode)
            {
                case KeyCode.B: tool = Tool.Draw; break;
                case KeyCode.V: tool = Tool.Select; break;
                case KeyCode.E: tool = Tool.Erase; break;
                case KeyCode.S: tool = Tool.Paint; break;
                case KeyCode.Escape:
                    if (sketch != null) { sketch = null; drag = DragKind.None; GUIUtility.hotControl = 0; }
                    else selected = null;
                    break;
                case KeyCode.Delete:
                case KeyCode.Backspace: used = Edit("Delete arrow", (d, id) => { bool ok = LevelEditing.Remove(d, id); selected = null; return ok; }); break;
                case KeyCode.L: used = Selected != null; if (used) ToggleLock(Selected.id); break;
                case KeyCode.R: used = Edit("Reverse arrow", LevelEditing.Reverse); break;
                case KeyCode.UpArrow: used = Edit("Move arrow", (d, id) => LevelEditing.Move(d, id, Dir.Up)); break;
                case KeyCode.DownArrow: used = Edit("Move arrow", (d, id) => LevelEditing.Move(d, id, Dir.Down)); break;
                case KeyCode.LeftArrow: used = Edit("Move arrow", (d, id) => LevelEditing.Move(d, id, Dir.Left)); break;
                case KeyCode.RightArrow: used = Edit("Move arrow", (d, id) => LevelEditing.Move(d, id, Dir.Right)); break;
                default: used = false; break;
            }
            if (!used) return;
            e.Use();
            Repaint();
        }

        /// <summary>Edits the selected arrow with Undo. Returns false if nothing is selected.</summary>
        bool Edit(string undoName, System.Func<LevelData, string, bool> change)
        {
            ArrowData a = Selected;
            if (a == null) return false;
            Undo.RecordObject(this, undoName);
            if (!change(level, a.id)) ShowNotification(new GUIContent("Không làm được: vướng mũi tên khác hoặc mép bảng"), 1.5);
            return true;
        }

        void ToggleLock(string id)
        {
            Undo.RecordObject(this, "Lock arrow");
            if (!lockedIds.Remove(id)) lockedIds.Add(id);
        }

        // ---------- Selected arrow panel ----------

        void SelectionPanel()
        {
            ArrowData a = Selected;
            if (a == null) return;

            EditorGUILayout.LabelField("Selected arrow", EditorStyles.boldLabel);
            float old = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 70;

            string newId = EditorGUILayout.DelayedTextField(new GUIContent("id", "Tên riêng của mũi tên trong màn, không được trùng"), a.id);
            if (newId != a.id)
            {
                Undo.RecordObject(this, "Rename arrow");
                string oldId = a.id;
                if (LevelEditing.Rename(level, oldId, newId))
                {
                    selected = a.id;
                    if (lockedIds.Remove(oldId)) lockedIds.Add(a.id);
                }
                else ShowNotification(new GUIContent("id rỗng hoặc bị trùng"), 1.5);
            }

            List<string> colors = ColorNames;
            using (new EditorGUILayout.HorizontalScope())
            {
                int index = colors.IndexOf(a.color);
                string[] options = index >= 0 ? colors.ToArray() : colors.Prepend(a.color ?? "(no color)").ToArray();
                int shown = index >= 0 ? index : 0;
                int picked = EditorGUILayout.Popup(new GUIContent("Color", "Màu mũi tên, lấy từ bảng màu trong GameConfig"), shown,
                    options.Select(o => new GUIContent(o)).ToArray(), GUILayout.MinWidth(60));
                if (picked != shown)
                {
                    Undo.RecordObject(this, "Change arrow color");
                    a.color = options[picked];
                }
                if (GUILayout.Button(new GUIContent("Auto", "Tự chọn màu khác các mũi tên nằm sát bên"), GUILayout.Width(60)))
                {
                    Undo.RecordObject(this, "Change arrow color");
                    a.color = LevelEditing.PickColor(level, LevelEditing.Cells(a), colors, a);
                }
            }

            string newPath = EditorGUILayout.DelayedTextField(new GUIContent("Path", "Các bước từ đuôi tới đầu: U, D, L, R"), a.path);
            if (newPath != a.path)
            {
                Undo.RecordObject(this, "Edit arrow path");
                if (!LevelEditing.SetPath(level, a.id, newPath))
                    ShowNotification(new GUIContent("Path sai, đè lên mũi tên khác hoặc ra ngoài bảng"), 1.5);
            }
            EditorGUILayout.LabelField(new GUIContent("Tail", "Ô đuôi của mũi tên (x, y), gốc (0,0) ở góc dưới trái"), new GUIContent($"({a.x}, {a.y})"));
            bool isLocked = lockedIds.Contains(a.id);
            if (EditorGUILayout.Toggle(new GUIContent("Lock (L)", "Giữ nguyên mũi tên này khi tạo tự động"), isLocked) != isLocked)
                ToggleLock(a.id);
            EditorGUILayout.LabelField(SolveInfo(a.id), EditorStyles.wordWrappedLabel);
            EditorGUIUtility.labelWidth = old;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Reverse (R)", "Đổi đầu thành đuôi"))) Edit("Reverse arrow", LevelEditing.Reverse);
                if (GUILayout.Button(new GUIContent("Delete (Del)", "Xóa mũi tên đang chọn"))) Edit("Delete arrow", (d, id) => { bool ok = LevelEditing.Remove(d, id); selected = null; return ok; });
            }
            EditorGUILayout.Space(10);
        }

        string SolveInfo(string id)
        {
            SolveOrder order = Report.Order;
            if (order == null) return "Chưa tính được lượt gỡ: sửa lỗi bố cục trước.";
            Arrow arrow = order.Sequence.Concat(order.Stuck).FirstOrDefault(x => x.Id == id);
            if (arrow == null) return "";
            string by = arrow.Blockers.Count == 0 ? "đi được ngay" : "bị chặn bởi " + string.Join(", ", arrow.Blockers.Select(b => b.Id));
            int round = order.RoundOf(arrow);
            return (round > 0 ? $"Gỡ ở lượt {round}, " : "Bị kẹt, ") + by + ".";
        }
    }
}
