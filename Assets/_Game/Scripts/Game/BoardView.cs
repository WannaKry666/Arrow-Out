using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Thứ tự vẽ, số lớn nằm trên.</summary>
    static class Layers
    {
        public const int PanelShadow = -1, Panel = 0, Dot = 1, Obstacle = 2, Glow = 4, Arrow = 5, Link = 7, Pipe = 11, Guide = 20, Confetti = 110;
    }

    /// <summary>Hình của bảng. Mỗi ô rộng 1 đơn vị, góc dưới trái của bảng ở gốc tọa độ.</summary>
    sealed class BoardView : MonoBehaviour
    {
        readonly Dictionary<Arrow, ArrowView> views = new Dictionary<Arrow, ArrowView>();
        Vector2 panelCenter;

        public static Vector3 Center(Cell c) => new Vector3(c.X + 0.5f, c.Y + 0.5f);

        public static Cell CellAt(Vector3 world) => new Cell(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        /// <summary>Vector dài 1 ô theo hướng cho trước.</summary>
        public static Vector3 Offset(Dir dir) => Center(new Cell(0, 0).Step(dir)) - Center(new Cell(0, 0));

        public bool AnyMoving => views.Values.Any(v => v && v.IsMoving);

        public bool IsMoving(ArrowGroup group) => group.Arrows.Any(a => views[a] && views[a].IsMoving);

        public ArrowView ViewOf(Arrow arrow) => views[arrow];

        public void Init(Board board)
        {
            panelCenter = new Vector2(board.Width / 2f, board.Height / 2f);
            AddPanel(board, "PanelShadow", Palette.PanelShadow, Layers.PanelShadow, -0.12f);
            AddPanel(board, "Panel", Palette.Panel, Layers.Panel, 0);

            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                {
                    SpriteRenderer dot = Shapes.NewSprite("Dot", transform, Shapes.Circle, Palette.Dot, Layers.Dot);
                    dot.transform.localPosition = Center(new Cell(x, y));
                    dot.transform.localScale = Vector3.one * 0.14f;
                }

            foreach (Corner corner in board.Corners) ObstacleView.Draw(corner, transform);
            foreach (Pipe pipe in board.Pipes) ObstacleView.Draw(pipe, transform);

            foreach (ArrowGroup group in board.Remaining)
            {
                foreach (Arrow arrow in group.Arrows)
                {
                    ArrowView view = New<ArrowView>("Arrow " + arrow.Id);
                    view.Init(arrow);
                    views[arrow] = view;
                }
                if (!group.IsLinked) continue;
                Arrow a = group.Arrows[0], b = group.Arrows[1];
                New<LinkView>($"Link {a}-{b}").Init(a, views[a], b, views[b]);
            }
        }

        void AddPanel(Board board, string objectName, Color color, int order, float drop)
        {
            SpriteRenderer panel = Shapes.NewSprite(objectName, transform, Shapes.Rounded, color, order);
            panel.drawMode = SpriteDrawMode.Sliced;
            panel.size = new Vector2(board.Width + 0.4f, board.Height + 0.4f);
            panel.transform.localPosition = new Vector3(board.Width / 2f, board.Height / 2f + drop);
        }

        /// <summary>Bảng phóng lên từ giữa khi vào màn.</summary>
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

        public void Escape(ArrowGroup group)
        {
            foreach (Arrow a in group.Arrows) views[a].Escape();
        }

        public void Bump(ArrowGroup group, Board board)
        {
            // Cả cặp dừng ở chỗ mũi tên vướng sớm hơn.
            int steps = group.Arrows.Min(board.FreeSteps);
            foreach (Arrow a in group.Arrows) views[a].Bump(steps);
        }

        /// <summary>Làm sáng nhóm được gợi ý cho tới khi nó thoát ra.</summary>
        public void ShowHint(ArrowGroup group)
        {
            foreach (Arrow a in group.Arrows) views[a].SetHinted(true);
        }

        T New<T>(string objectName) where T : Component
        {
            T component = new GameObject(objectName).AddComponent<T>();
            component.transform.SetParent(transform, false);
            return component;
        }
    }
}
