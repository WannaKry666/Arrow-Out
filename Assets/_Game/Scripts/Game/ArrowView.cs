using System.Collections;
using System.Collections.Generic;
using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Draws one arrow and slides it along its escape route, the body following the head.</summary>
    sealed class ArrowView : MonoBehaviour
    {
        // Units are cells.
        // Line thickness follows the screen (see SetStroke), so it changes with the board size; the head is sized from it.
        const float MinWidth = 0.12f, MaxWidth = 0.3f;
        const float HeadLengthRatio = 2.2f, HeadWidthRatio = 2.6f; // head size as multiples of the line width
        const float MaxHeadLength = 0.5f, MaxHeadWidth = 0.6f;     // the tip stays inside the cell
        const float HeadBack = 0.08f;   // share of the head that overlaps the end of the line
        const float TailExtra = 0.28f;  // tail extends behind the first cell center
        const int CellsPastEdge = 8;    // enough for the whole arrow to leave the screen
        const float GlowRatio = 0.36f;  // extra hint outline width on each side, as a share of the line width
        const float PulseRatio = 0.14f;

        float width = 0.2f, headLength = 0.44f, headWidth = 0.52f;
        float HeadOffset => headLength * (0.5f - HeadBack); // head center past the cell center, so the line runs into its base

        readonly List<Vector3> track = new List<Vector3>(); // body, then escape route, then the stretch off the board
        readonly List<Vector3> visible = new List<Vector3>();
        float length;
        float tail; // tail position along the track, in cells
        Strip line, glowLine;
        SpriteRenderer head, glowHead;
        Color color;

        public bool IsMoving { get; private set; }
        public bool IsHinted => glowLine.Visible;
        public Vector3 HeadPosition => At(tail + length);

        /// <param name="cellsFromTail">Distance from the tail, measured along the body.</param>
        public Vector3 PointOnBody(int cellsFromTail) => At(tail + cellsFromTail);

        public void Init(Arrow arrow)
        {
            color = GameConfig.Current.ColorOf(arrow.Color);
            length = arrow.Body.Count - 1;
            foreach (Cell c in arrow.Body) track.Add(BoardView.Center(c));
            foreach (Cell c in arrow.Route) track.Add(BoardView.Center(c));
            Vector3 outside = track[track.Count - 1];
            for (int i = 0; i < arrow.Body.Count + CellsPastEdge; i++)
            {
                outside += BoardView.Offset(arrow.HeadDir);
                track.Add(outside);
            }

            glowLine = Strip.Create("GlowLine", transform, Palette.Hint, width, Layers.Glow, roundStart: true);
            line = Strip.Create("Line", transform, color, width, Layers.Arrow, roundStart: true);
            glowHead = Shapes.NewSprite("GlowHead", transform, Shapes.Triangle, Palette.Hint, Layers.Glow);
            head = Shapes.NewSprite("Head", transform, Shapes.Triangle, color, Layers.Arrow + 1);
            SetHinted(false);
            SetStroke(width);
        }

        /// <summary>Sets the line width in cells, clamped to a readable range; the head is resized to match.</summary>
        public void SetStroke(float cells)
        {
            width = Mathf.Clamp(cells, MinWidth, MaxWidth);
            headLength = Mathf.Min(width * HeadLengthRatio, MaxHeadLength);
            headWidth = Mathf.Min(width * HeadWidthRatio, MaxHeadWidth);
            line.Width = width;
            glowLine.Width = width;
            head.transform.localScale = new Vector3(headLength, headWidth, 1);
            Place(tail);
        }

        public void SetHinted(bool on)
        {
            glowLine.Visible = glowHead.enabled = on;
        }

        void Update()
        {
            if (!IsHinted) return;
            float border = width * (GlowRatio + PulseRatio * Mathf.Sin(Time.time * 6));
            glowLine.Width = width + 2 * border;
            // Scaling the triangle around its incircle center keeps the outline even on all three sides.
            float side = Mathf.Sqrt(headLength * headLength + headWidth * headWidth / 4);
            float inradius = headLength * headWidth / (headWidth + 2 * side);
            float bigger = border / inradius;
            glowHead.transform.localScale = head.transform.localScale * (1 + bigger);
            glowHead.transform.localPosition = head.transform.localPosition
                + head.transform.right * ((headLength / 2 - inradius) * bigger);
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

        /// <summary>Moves up to the obstacle, then backs off.</summary>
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

            // Exactly at a cell center, the head faces the segment just travelled.
            int segment = Mathf.Max(Mathf.CeilToInt(end) - 1, 0);
            Vector3 dir = track[segment + 1] - track[segment];
            Quaternion turn = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            head.transform.localPosition = glowHead.transform.localPosition = At(end) + dir * HeadOffset;
            head.transform.localRotation = glowHead.transform.localRotation = turn;
        }

        Vector3 At(float s)
        {
            // Negative s is the part of the tail before the first cell, extended straight along the first segment.
            int i = Mathf.Clamp(Mathf.FloorToInt(s), 0, track.Count - 2);
            return Vector3.LerpUnclamped(track[i], track[i + 1], s - i);
        }
    }
}
