using System.Collections.Generic;
using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Vẽ vật cố định. Mũi tên trườn phía trên góc, nhưng chui khuất bên trong ống.</summary>
    static class ObstacleView
    {
        const float EdgeReach = 0.46f; // từ tâm ô gần tới mép ô

        public static void Draw(Corner corner, Transform parent)
        {
            SpriteRenderer tile = Shapes.NewSprite("Corner " + corner.Cell, parent, Shapes.Rounded, Palette.Obstacle,
                Layers.Obstacle);
            tile.transform.localPosition = BoardView.Center(corner.Cell);
            tile.drawMode = SpriteDrawMode.Sliced;
            tile.size = Vector2.one * (EdgeReach * 2);

            // Rãnh nối hai cạnh mở cho thấy mũi tên sẽ rẽ về đâu.
            Strip.Create("Groove", tile.transform, Palette.ObstacleLight, 0.46f, Layers.Obstacle + 1).SetPoints(
                BoardView.Offset(corner.OpenA) * EdgeReach, Vector3.zero, BoardView.Offset(corner.OpenB) * EdgeReach);
        }

        public static void Draw(Pipe pipe, Transform parent)
        {
            int last = pipe.Cells.Count - 1;
            Vector3 outA = -BoardView.Offset(pipe.Steps[0]);
            Vector3 outB = BoardView.Offset(pipe.Steps[last - 1]);
            Vector3 a = BoardView.Center(pipe.Cells[0]), b = BoardView.Center(pipe.Cells[last]);

            var points = new List<Vector3> { a + outA * EdgeReach };
            foreach (Cell c in pipe.Cells) points.Add(BoardView.Center(c));
            points.Add(b + outB * EdgeReach);

            Transform root = new GameObject("Pipe " + pipe.Cells[0]).transform;
            root.SetParent(parent, false);
            Strip.Create("Wall", root, Palette.Obstacle, 0.8f, Layers.Pipe).SetPoints(points);
            Strip.Create("Shine", root, Palette.ObstacleLight, 0.3f, Layers.Pipe + 1).SetPoints(points);
            Mouth(root, a, outA);
            Mouth(root, b, outB);
        }

        static void Mouth(Transform root, Vector3 center, Vector3 outward)
        {
            Strip.Create("Collar", root, Palette.Obstacle, 0.96f, Layers.Pipe + 2)
                .SetPoints(center + outward * 0.2f, center + outward * EdgeReach);
            Strip.Create("Opening", root, Palette.Ink, 0.74f, Layers.Pipe + 3)
                .SetPoints(center + outward * 0.34f, center + outward * EdgeReach);
        }
    }
}
