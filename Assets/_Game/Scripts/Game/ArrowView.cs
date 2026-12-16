using System.Collections;
using System.Collections.Generic;
using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Vẽ một mũi tên và cho nó trườn dọc đường thoát, thân đi theo đầu.</summary>
    sealed class ArrowView : MonoBehaviour
    {
        // Đơn vị là ô.
        const float Width = 0.2f;
        const float HeadLength = 0.5f;
        const float HeadWidth = 0.44f;
        const float HeadOffset = 0.21f; // tâm đầu mũi tên vượt quá tâm ô; mũi gần chạm mép ô
        const float TailExtra = 0.28f;  // đuôi kéo dài ra sau tâm ô đầu tiên
        const int CellsPastEdge = 8;    // đủ để cả mũi tên ra khỏi màn hình
        const float GlowWidth = 0.1f;   // viền gợi ý rộng thêm mỗi bên
        const float GlowPulse = 0.04f;

        readonly List<Vector3> track = new List<Vector3>(); // thân, rồi đường thoát, rồi đoạn ngoài bảng
        readonly List<Vector3> visible = new List<Vector3>();
        float length;
        float tail; // vị trí đuôi trên track, tính bằng ô
        Strip line, glowLine;
        SpriteRenderer head, glowHead;
        Color color;

        public bool IsMoving { get; private set; }
        public bool IsHinted => glowLine.Visible;
        public Vector3 HeadPosition => At(tail + length);

        /// <param name="cellsFromTail">Khoảng cách tới đuôi, tính dọc theo thân.</param>
        public Vector3 PointOnBody(int cellsFromTail) => At(tail + cellsFromTail);

        public void Init(Arrow arrow)
        {
            color = GameConfig.Current.ColorOf(arrow.Color);
            length = arrow.Body.Count - 1;
            foreach (Cell c in arrow.Body) track.Add(BoardView.Center(c));
            foreach (Cell c in arrow.Route.Cells) track.Add(BoardView.Center(c));
            Vector3 outside = track[track.Count - 1];
            for (int i = 0; i < arrow.Body.Count + CellsPastEdge; i++)
            {
                outside += BoardView.Offset(arrow.Route.ExitDir);
                track.Add(outside);
            }

            glowLine = Strip.Create("GlowLine", transform, Palette.Hint, Width, Layers.Glow, roundStart: true);
            line = Strip.Create("Line", transform, color, Width, Layers.Arrow, roundStart: true);
            glowHead = Shapes.NewSprite("GlowHead", transform, Shapes.Triangle, Palette.Hint, Layers.Glow);
            head = Shapes.NewSprite("Head", transform, Shapes.Triangle, color, Layers.Arrow + 1);
            head.transform.localScale = new Vector3(HeadLength, HeadWidth, 1);
            SetHinted(false);
            Place(0);
        }

        public void SetHinted(bool on)
        {
            glowLine.Visible = glowHead.enabled = on;
        }

        void Update()
        {
            if (!IsHinted) return;
            float border = GlowWidth + GlowPulse * Mathf.Sin(Time.time * 6);
            glowLine.Width = Width + 2 * border;
            // Phóng tam giác quanh tâm đường tròn nội tiếp thì viền đều ba cạnh.
            float side = Mathf.Sqrt(HeadLength * HeadLength + HeadWidth * HeadWidth / 4);
            float inradius = HeadLength * HeadWidth / (HeadWidth + 2 * side);
            float bigger = border / inradius;
            glowHead.transform.localScale = head.transform.localScale * (1 + bigger);
            glowHead.transform.localPosition = head.transform.localPosition
                + head.transform.right * ((HeadLength / 2 - inradius) * bigger);
        }

        public void Escape()
        {
            SetHinted(false);
            StartCoroutine(Run());

            IEnumerator Run()
            {
                IsMoving = true;
                float end = track.Count - 1 - length;
                for (float s = 0; s < end; s += GameConfig.Current.escapeSpeed * Time.deltaTime)
                {
                    Place(s);
                    yield return null;
                }
                Destroy(gameObject);
            }
        }

        /// <summary>Đi tới chỗ vướng rồi lùi về.</summary>
        public void Bump(int freeSteps)
        {
            StartCoroutine(Run());

            IEnumerator Run()
            {
                IsMoving = true;
                Paint(Palette.Warning);
                float reach = freeSteps + GameConfig.Current.bumpReach;
                for (float s = 0; s < reach; s += GameConfig.Current.bumpSpeed * Time.deltaTime)
                {
                    Place(s);
                    yield return null;
                }
                for (float s = reach; s > 0; s -= GameConfig.Current.bumpSpeed * Time.deltaTime)
                {
                    Place(s);
                    yield return null;
                }
                Place(0);
                Paint(color);
                IsMoving = false;
            }
        }

        void Paint(Color c)
        {
            line.Color = c;
            head.color = c;
        }

        void Place(float start)
        {
            tail = start;
            float end = start + length;
            visible.Clear();
            float back = start - TailExtra;
            visible.Add(At(back));
            for (int i = Mathf.FloorToInt(back) + 1; i < end; i++) visible.Add(track[i]);
            visible.Add(At(end));
            line.SetPoints(visible);
            glowLine.SetPoints(visible);

            // Tại đúng tâm ô, đầu quay theo đoạn vừa đi.
            int segment = Mathf.Max(Mathf.CeilToInt(end) - 1, 0);
            Vector3 dir = track[segment + 1] - track[segment];
            Quaternion turn = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            head.transform.localPosition = glowHead.transform.localPosition = At(end) + dir * HeadOffset;
            head.transform.localRotation = glowHead.transform.localRotation = turn;
        }

        Vector3 At(float s)
        {
            // s âm là phần đuôi nằm trước ô đầu tiên, kéo thẳng theo đoạn đầu.
            int i = Mathf.Clamp(Mathf.FloorToInt(s), 0, track.Count - 2);
            return Vector3.LerpUnclamped(track[i], track[i + 1], s - i);
        }
    }
}
