using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using ArrowOut.Game;
using UnityEditor;
using UnityEngine;

namespace ArrowOut.Editor
{
    /// <summary>Draws the board in the level editor: grid, arrows, solve rounds and error spots.</summary>
    sealed class GridCanvas
    {
        static readonly Color Board = new Color(1, 1, 1, 0.95f);
        static readonly Color CellLine = new Color(0.78f, 0.85f, 0.9f);
        static readonly Color OutsideFill = new Color(0.5f, 0.55f, 0.6f, 0.3f); // cells outside the board shape
        static readonly Color OutsideHatch = new Color(0.75f, 0.8f, 0.85f, 0.35f);
        static readonly Color ErrorFill = new Color(0.84f, 0.15f, 0.24f, 0.55f);
        static readonly Color StuckRing = new Color(0.84f, 0.15f, 0.24f);
        static readonly Color SelectRing = new Color(1f, 0.76f, 0.1f);
        static readonly Color NextHalo = new Color(0.72f, 0.74f, 0.8f); // opaque, since overlapping translucent fills would blotch
        static readonly Color BlockLine = new Color(0.84f, 0.15f, 0.24f, 0.75f);
        static readonly Color Handle = Color.white;
        static readonly Color Ink = new Color32(0x2B, 0x2D, 0x42, 0xFF); // same as Palette.Ink in the game

        /// <summary>Analysis overlays, toggled from the window.</summary>
        public sealed class Overlay
        {
            public bool Free;       // black and white outline on arrows free at start
            public bool Blockers;   // thin line from an arrow head to whatever blocks it
            public readonly HashSet<string> Hidden = new HashSet<string>(); // already removed on the "Solve order" slider
            public string Next;     // arrow removed at the next step
        }

        Rect boardRect;
        float cell;
        int width, height;

        /// <summary>Cell under the mouse; null if the mouse is off the board.</summary>
        public Cell? Hover { get; private set; }

        public Rect BoardRect => boardRect;

        /// <summary>Small preview, used for the candidate list: no round numbers, no handles.</summary>
        public void DrawThumbnail(Rect area, LevelData level) => Draw(area, level, null, null, null, Color.clear, null, true);

        /// <param name="report">Validation result, for drawing round numbers and stuck arrows; may be null.</param>
        /// <param name="selected">Id of the selected arrow, may be null.</param>
        /// <param name="sketch">Stroke being drawn, may be null.</param>
        /// <param name="locked">Ids of arrows locked for generation, may be null.</param>
        public void Draw(Rect area, LevelData level, LevelReport report, string selected, IReadOnlyList<Cell> sketch,
            Color sketchColor, ICollection<string> locked = null, bool compact = false, Overlay overlay = null)
        {
            width = Mathf.Max(1, level.width);
            height = Mathf.Max(1, level.height);
            float margin = compact ? 4 : 16;
            cell = Mathf.Floor(Mathf.Min((area.width - margin) / width, (area.height - margin) / height));
            cell = Mathf.Max(cell, compact ? 2 : 8);
            var size = new Vector2(cell * width, cell * height);
            boardRect = new Rect(area.center - size / 2, size);

            Hover = CellAt(Event.current.mousePosition);
            if (Event.current.type != EventType.Repaint) return;

            BoardShape shape = BoardShape.Of(level);
            if (shape.IsFull) EditorGUI.DrawRect(boardRect, Board);
            else
            {
                // Cells outside the shape: faded fill with hatching so the frame stays visible and cells can be painted back in.
                EditorGUI.DrawRect(boardRect, OutsideFill);
                foreach (Cell c in shape.Cells()) EditorGUI.DrawRect(CellRect(c), Board);
                if (!compact)
                {
                    Handles.color = OutsideHatch;
                    for (int x = 0; x < width; x++)
                        for (int y = 0; y < height; y++)
                        {
                            var c = new Cell(x, y);
                            if (shape.Contains(c)) continue;
                            Rect r = CellRect(c);
                            Handles.DrawLine(new Vector2(r.xMin + 2, r.yMax - 2), new Vector2(r.xMax - 2, r.yMin + 2));
                        }
                }
            }
            for (int x = 0; x <= width; x++)
                EditorGUI.DrawRect(new Rect(boardRect.x + x * cell, boardRect.y, 1, boardRect.height), CellLine);
            for (int y = 0; y <= height; y++)
                EditorGUI.DrawRect(new Rect(boardRect.x, boardRect.y + y * cell, boardRect.width, 1), CellLine);

            var rounds = new Dictionary<string, int>();
            var stuck = new HashSet<string>();
            if (report?.Order != null)
            {
                foreach (Arrow a in report.Order.Sequence) rounds[a.Id] = report.Order.RoundOf(a);
                foreach (Arrow a in report.Order.Stuck) stuck.Add(a.Id);
            }

            ArrowData[] arrows = (level.arrows ?? new ArrowData[0])
                .Where(a => overlay == null || !overlay.Hidden.Contains(a.id)).ToArray();
            Dictionary<string, Arrow> pieces = report?.Order == null
                ? new Dictionary<string, Arrow>()
                : report.Order.Sequence.Concat(report.Order.Stuck).ToDictionary(a => a.Id);
            var free = new HashSet<string>();
            if (overlay != null && overlay.Free)
                foreach (ArrowData a in arrows)
                    if (pieces.TryGetValue(a.id, out Arrow p) && !p.Blockers.Any(b => !overlay.Hidden.Contains(b.Id)))
                        free.Add(a.id);

            foreach (ArrowData a in arrows)
            {
                List<Cell> cells = LevelEditing.Cells(a);
                if (cells == null) continue;
                if (a.id == selected) Strip(cells, cell * 0.72f, SelectRing);
                else if (overlay != null && a.id == overlay.Next) Strip(cells, cell * 0.9f, NextHalo);
                DrawArrow(cells, ColorOf(a.color), stuck.Contains(a.id) ? StuckRing : (Color?)null, free.Contains(a.id));
            }

            if (sketch != null && sketch.Count > 0)
            {
                var c = new Color(sketchColor.r, sketchColor.g, sketchColor.b, 0.6f);
                if (sketch.Count >= 2) DrawArrow(sketch.ToList(), c, null);
                else EditorGUI.DrawRect(CellRect(sketch[0]), c);
            }

            foreach (Cell c in Overlaps(level))
                EditorGUI.DrawRect(CellRect(c), ErrorFill);

            if (compact) return;
            if (overlay != null && overlay.Blockers) BlockerLines(arrows, pieces, selected);
            foreach (ArrowData a in arrows)
            {
                List<Cell> cells = LevelEditing.Cells(a);
                if (cells == null) continue;
                if (locked != null && locked.Contains(a.id)) Lock(cells[cells.Count / 2]);
                string label = rounds.TryGetValue(a.id, out int r) ? r.ToString() : stuck.Contains(a.id) ? "✗" : "";
                if (label != "") Label(cells[0], label);
                if (a.id == selected) { Grip(cells[0]); Grip(cells[cells.Count - 1]); }
            }
        }

        public Cell? CellAt(Vector2 mouse)
        {
            if (!boardRect.Contains(mouse) || cell <= 0) return null;
            int x = Mathf.FloorToInt((mouse.x - boardRect.x) / cell);
            int y = height - 1 - Mathf.FloorToInt((mouse.y - boardRect.y) / cell);
            return new Cell(Mathf.Clamp(x, 0, width - 1), Mathf.Clamp(y, 0, height - 1));
        }

        /// <summary>Cell nearest the mouse, even when the mouse leaves the board during a drag.</summary>
        public Cell CellAtClamped(Vector2 mouse)
        {
            Vector2 p = new Vector2(Mathf.Clamp(mouse.x, boardRect.xMin, boardRect.xMax - 1),
                                    Mathf.Clamp(mouse.y, boardRect.yMin, boardRect.yMax - 1));
            return CellAt(p) ?? new Cell(0, 0);
        }

        Rect CellRect(Cell c) => new Rect(boardRect.x + c.X * cell, boardRect.y + (height - 1 - c.Y) * cell, cell, cell);

        Vector2 Center(Cell c) => CellRect(c).center;

        // Each blocked arrow: a line from its head to the first obstacle on its escape route. The selected arrow is drawn bolder.
        void BlockerLines(ArrowData[] arrows, Dictionary<string, Arrow> pieces, string selected)
        {
            var owner = new Dictionary<Cell, string>();
            foreach (ArrowData a in arrows)
                foreach (Cell c in LevelEditing.Cells(a) ?? new List<Cell>())
                    owner[c] = a.id;

            foreach (ArrowData a in arrows)
            {
                if (!pieces.TryGetValue(a.id, out Arrow p) || p.Route == null) continue;
                Cell? hit = null;
                foreach (Cell c in p.Route)
                    if (owner.ContainsKey(c)) { hit = c; break; }
                if (!(hit is Cell h) || !Inside(p.Head)) continue;

                bool strong = a.id == selected;
                Color color = strong ? new Color(BlockLine.r, BlockLine.g, BlockLine.b, 1) : BlockLine;
                Handles.color = color;
                Handles.DrawAAPolyLine(strong ? 4 : 2.5f, Center(p.Head), Center(h));
                Handles.DrawSolidDisc(Center(h), Vector3.forward, cell * (strong ? 0.12f : 0.09f));
            }
        }

        // The free-at-start outline is drawn in two layers, black then white, to stand out on every arrow color.
        void DrawArrow(List<Cell> cells, Color color, Color? ring, bool free = false)
        {
            float thick = cell * 0.42f;
            if (ring is Color r) Strip(cells, thick + cell * 0.16f, r);
            if (free)
            {
                Strip(cells, thick + cell * 0.2f, Ink);
                Strip(cells, thick + cell * 0.1f, Color.white);
            }
            Strip(cells, thick, color);

            // Arrow head: a triangle sticking out ahead of the head cell in its direction.
            Cell head = cells[cells.Count - 1];
            if (!Inside(head) || !Inside(cells[0])) return;
            Vector2 dir = Center(head) - Center(cells[cells.Count - 2]);
            dir.Normalize();
            var side = new Vector2(-dir.y, dir.x);
            Vector2 tip = Center(head) + dir * cell * 0.45f;
            Vector2 back = Center(head) + dir * cell * 0.02f;
            Handles.color = color;
            Handles.DrawAAConvexPolygon(tip, back + side * cell * 0.36f, back - side * cell * 0.36f);

            // Tail: a small dot to tell it apart from the head.
            Handles.color = Color.Lerp(color, Color.white, 0.55f);
            Handles.DrawSolidDisc(Center(cells[0]), Vector3.forward, thick * 0.22f);
        }

        void Strip(List<Cell> cells, float thick, Color color)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                Vector2 p = Center(cells[i]);
                if (i == cells.Count - 1 || !Inside(cells[i]) || !Inside(cells[i + 1])) continue;
                Vector2 q = Center(cells[i + 1]);
                Vector2 min = Vector2.Min(p, q) - Vector2.one * thick / 2;
                Vector2 max = Vector2.Max(p, q) + Vector2.one * thick / 2;
                EditorGUI.DrawRect(Rect.MinMaxRect(min.x, min.y, max.x, max.y), color);
            }
        }

        void Label(Cell c, string text)
        {
            if (!Inside(c)) return;
            var style = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Mathf.RoundToInt(cell * 0.3f), 9, 20),
                normal = { textColor = Color.white }
            };
            Rect r = CellRect(c);
            float d = cell * 0.46f;
            var disc = new Rect(r.center.x - d / 2, r.center.y - d / 2, d, d);
            Handles.color = new Color(0.17f, 0.18f, 0.26f, 0.85f);
            Handles.DrawSolidDisc(disc.center, Vector3.forward, d / 2);
            GUI.Label(disc, text, style);
        }

        // Small padlock in the middle of a locked arrow: rectangular body, upside-down U shackle.
        void Lock(Cell c)
        {
            if (!Inside(c)) return;
            Vector2 m = CellRect(c).center;
            float s = cell * 0.16f;
            Handles.color = Ink;
            Handles.DrawSolidDisc(m, Vector3.forward, s * 1.9f);
            float t = Mathf.Max(1.5f, s * 0.3f);   // shackle thickness
            float top = m.y - s * 1.05f;
            EditorGUI.DrawRect(new Rect(m.x - s * 0.7f, top, t, s), Color.white);            // shackle left
            EditorGUI.DrawRect(new Rect(m.x + s * 0.7f - t, top, t, s), Color.white);        // shackle right
            EditorGUI.DrawRect(new Rect(m.x - s * 0.7f, top, s * 1.4f, t), Color.white);     // shackle top
            EditorGUI.DrawRect(new Rect(m.x - s, m.y - s * 0.15f, s * 2, s * 1.2f), Color.white); // body
        }

        // Handles on the head and tail of the selected arrow: drag here to extend or shorten.
        void Grip(Cell c)
        {
            if (!Inside(c)) return;
            Rect r = CellRect(c);
            float s = cell * 0.2f;
            var corner = new Rect(r.xMax - s - 2, r.yMin + 2, s, s);
            EditorGUI.DrawRect(new Rect(corner.x - 1, corner.y - 1, s + 2, s + 2), Ink);
            EditorGUI.DrawRect(corner, Handle);
        }

        bool Inside(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < width && c.Y < height;

        public static Color ColorOf(string name)
        {
            GameConfig config = GameConfig.Current;
            return config != null && config.HasArrowColor(name) ? config.ColorOf(name) : Ink;
        }

        /// <summary>Board cells covered by two or more arrows (including an arrow overlapping itself).</summary>
        static IEnumerable<Cell> Overlaps(LevelData level)
        {
            var seen = new HashSet<Cell>();
            var twice = new HashSet<Cell>();
            foreach (ArrowData a in level.arrows ?? new ArrowData[0])
                foreach (Cell c in LevelEditing.Cells(a) ?? new List<Cell>())
                    if (!seen.Add(c)) twice.Add(c);
            return twice.Where(c => c.X >= 0 && c.Y >= 0 && c.X < level.width && c.Y < level.height);
        }
    }
}
