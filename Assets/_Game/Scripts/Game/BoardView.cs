using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Sorting order, higher draws on top.</summary>
    static class Layers
    {
        public const int PanelShadow = -1, Panel = 0, Dot = 1, Glow = 4, Arrow = 5, Guide = 20, Confetti = 110;
    }

    /// <summary>Visuals of the board. Each cell is 1 unit wide, the board's bottom-left corner is at the origin.</summary>
    sealed class BoardView : MonoBehaviour
    {
        readonly Dictionary<Arrow, ArrowView> views = new Dictionary<Arrow, ArrowView>();
        Vector2 panelCenter;

        public static Vector3 Center(Cell c) => new Vector3(c.X + 0.5f, c.Y + 0.5f);

        public static Cell CellAt(Vector3 world) => new Cell(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        /// <summary>A one-cell vector in the given direction.</summary>
        public static Vector3 Offset(Dir dir) => Center(new Cell(0, 0).Step(dir)) - Center(new Cell(0, 0));

        public bool AnyMoving => views.Values.Any(v => v && v.IsMoving);

        public bool IsMoving(Arrow arrow) => views[arrow] && views[arrow].IsMoving;

        public ArrowView ViewOf(Arrow arrow) => views[arrow];

        public void Init(Board board)
        {
            panelCenter = new Vector2(board.Width / 2f, board.Height / 2f);
            AddPanel(board, "PanelShadow", Palette.PanelShadow, Layers.PanelShadow, -0.12f);
            AddPanel(board, "Panel", Palette.Panel, Layers.Panel, 0);

            foreach (Cell c in board.Shape.Cells())
            {
                SpriteRenderer dot = Shapes.NewSprite("Dot", transform, Shapes.Circle, Palette.Dot, Layers.Dot);
                dot.transform.localPosition = Center(c);
                dot.transform.localScale = Vector3.one * 0.14f;
            }

            foreach (Arrow arrow in board.Remaining)
            {
                ArrowView view = New<ArrowView>("Arrow " + arrow.Id);
                view.Init(arrow);
                views[arrow] = view;
            }
        }

        /// <summary>Line width of every arrow still on the board, in cells.</summary>
        public void SetStroke(float cells)
        {
            foreach (ArrowView v in views.Values)
                if (v) v.SetStroke(cells);
        }

        const float PanelPad = 0.2f; // panel sticks out past the cells on each side

        void AddPanel(Board board, string objectName, Color color, int order, float drop)
        {
            if (board.Shape.IsFull)
            {
                AddTile(objectName, color, order, new Vector2(board.Width + 2 * PanelPad, board.Height + 2 * PanelPad),
                    new Vector3(board.Width / 2f, board.Height / 2f + drop));
                return;
            }

            // Custom-shaped board: one rounded tile per cell, overlapping into a panel that follows the shape.
            var group = new GameObject(objectName).transform;
            group.SetParent(transform, false);
            foreach (Cell c in board.Shape.Cells())
            {
                SpriteRenderer tile = AddTile("Tile", color, order, Vector2.one * (1 + 2 * PanelPad), Center(c) + new Vector3(0, drop));
                tile.transform.SetParent(group, true);
            }
        }

        SpriteRenderer AddTile(string objectName, Color color, int order, Vector2 size, Vector3 position)
        {
            SpriteRenderer panel = Shapes.NewSprite(objectName, transform, Shapes.Rounded, color, order);
            panel.drawMode = SpriteDrawMode.Sliced;
            panel.size = size;
            panel.transform.localPosition = position;
            return panel;
        }

        /// <summary>The board pops up from the center when a level starts.</summary>
        public IEnumerator PopIn(float seconds)
        {
            var middle = new Vector3(panelCenter.x, panelCenter.y);
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float left = 1 - t / seconds;
                float scale = 1 - 0.15f * left * left * left;
                transform.localScale = Vector3.one * scale;
                transform.localPosition = middle * (1 - scale);
                yield return null;
            }
            transform.localScale = Vector3.one;
            transform.localPosition = Vector3.zero;
        }

        public void Escape(Arrow arrow) => views[arrow].Escape();

        public void Bump(Arrow arrow, Board board) => views[arrow].Bump(board.FreeSteps(arrow));

        /// <summary>Highlights the hinted arrow until it escapes.</summary>
        public void ShowHint(Arrow arrow) => views[arrow].SetHinted(true);

        T New<T>(string objectName) where T : Component
        {
            T component = new GameObject(objectName).AddComponent<T>();
            component.transform.SetParent(transform, false);
            return component;
        }
    }
}
