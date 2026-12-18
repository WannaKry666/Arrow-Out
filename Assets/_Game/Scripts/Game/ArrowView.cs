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
        // Hint shine: a soft wide streak with a brighter narrow core, both inside the line.
        const float ShineWidthRatio = 0.7f, ShineCoreWidthRatio = 0.4f; // as a share of the line width
        const float ShineCoreShare = 0.55f, ShineSoftAlpha = 0.5f;      // core length share, how much less the soft streak shows
        const float HeadFlashReach = 0.6f, HeadFlash = 0.45f;            // cells around the head where it lights up, how much
        // Hint path: a thin line in the arrow's color, a little paler, from the head off the edge of the screen.
        const float PathWidthRatio = 0.4f, PathPaler = 0.35f;
        const float PathCells = 200; // far enough past the board to leave any screen

        float width = 0.2f, headLength = 0.44f, headWidth = 0.52f;
        float HeadOffset => headLength * (0.5f - HeadBack); // head center past the cell center, so the line runs into its base

        readonly List<Vector3> track = new List<Vector3>(); // body, then escape route, then the stretch off the board
        readonly List<Vector3> visible = new List<Vector3>();
        float length;
        float tail; // tail position along the track, in cells
        Strip line, shine, shineCore, path;
        Vector3 pathEnd; // well off the screen, along the escape route
        SpriteRenderer head;
        Color color, painted;
        bool hinted;
        float shineClock;

        public bool IsMoving { get; private set; }
        public bool IsHinted => hinted;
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
            pathEnd = outside + BoardView.Offset(arrow.HeadDir) * PathCells;
            for (int i = 0; i < arrow.Body.Count + CellsPastEdge; i++)
            {
                outside += BoardView.Offset(arrow.HeadDir);
                track.Add(outside);
            }

            painted = color;
            path = Strip.Create("Path", transform, Color.Lerp(color, Color.white, PathPaler), width, Layers.Arrow - 1);
            line = Strip.Create("Line", transform, color, width, Layers.Arrow, roundStart: true);
            head = Shapes.NewSprite("Head", transform, Shapes.Triangle, color, Layers.Arrow + 1);
            shine = Strip.Create("Shine", transform, Color.clear, width, Layers.Arrow + 2, roundStart: true, roundEnd: true);
            shineCore = Strip.Create("ShineCore", transform, Color.clear, width, Layers.Arrow + 3, roundStart: true, roundEnd: true);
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
            shine.Width = width * ShineWidthRatio;
            shineCore.Width = width * ShineCoreWidthRatio;
            path.Width = width * PathWidthRatio;
            head.transform.localScale = new Vector3(headLength, headWidth, 1);
            Place(tail);
        }

        /// <summary>Shows or hides the hint: a light streak running from the tail to the head, over and over.</summary>
        public void SetHinted(bool on)
        {
            hinted = on;
            shineClock = 0;
            shine.Visible = shineCore.Visible = false;
            head.color = painted;
            // Starts under the head, so it seems to come out of the tip.
            path.SetPoints(head.transform.localPosition, pathEnd);
            path.Visible = on;
        }

        void Update()
        {
            if (!hinted) return;
            GameConfig config = GameConfig.Current;
            float half = config.hintShineLength / 2;
            float from = tail - TailExtra - half, headAt = tail + length, to = headAt + half;
            float travel = (to - from) / config.hintShineSpeed;
            shineClock += Time.deltaTime;
            float t = shineClock % (travel + config.hintShinePause);
            bool running = t < travel;
            float center = from + t * config.hintShineSpeed;

            // Opaque colors mixed with the arrow's own, so overlapping joins on bends show no brighter spots.
            Color soft = Color.Lerp(painted, Palette.Hint, config.hintShineAlpha * ShineSoftAlpha);
            Color core = Color.Lerp(painted, Palette.Hint, config.hintShineAlpha);
            shine.Visible = running && Streak(shine, center - half, center + half, soft);
            shineCore.Visible = running && Streak(shineCore, center - half * ShineCoreShare, center + half * ShineCoreShare, core);

            // The head lights up as the streak reaches it.
            float flash = running ? Mathf.Clamp01(1 - Mathf.Abs(center - headAt) / HeadFlashReach) : 0;
            head.color = Color.Lerp(painted, Color.white, HeadFlash * flash * flash);
        }

        /// <summary>Lays the strip along the body between two track positions, cut to the visible body. False if nothing is left.</summary>
        bool Streak(Strip strip, float a, float b, Color c)
        {
            a = Mathf.Max(a, tail - TailExtra);
            b = Mathf.Min(b, tail + length);
            if (b - a < 0.02f) return false;
            visible.Clear();
            visible.Add(At(a));
            for (int i = Mathf.FloorToInt(a) + 1; i < b; i++) visible.Add(track[i]);
            visible.Add(At(b));
            strip.Color = c;
            strip.SetPoints(visible);
            return true;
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
            painted = c;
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

            // Exactly at a cell center, the head faces the segment just travelled.
            int segment = Mathf.Max(Mathf.CeilToInt(end) - 1, 0);
            Vector3 dir = track[segment + 1] - track[segment];
            Quaternion turn = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            head.transform.localPosition = At(end) + dir * HeadOffset;
            head.transform.localRotation = turn;
        }

        Vector3 At(float s)
        {
            // Negative s is the part of the tail before the first cell, extended straight along the first segment.
            int i = Mathf.Clamp(Mathf.FloorToInt(s), 0, track.Count - 2);
            return Vector3.LerpUnclamped(track[i], track[i + 1], s - i);
        }
    }
}
