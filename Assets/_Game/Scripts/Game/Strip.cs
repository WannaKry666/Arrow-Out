using System.Collections.Generic;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>
    /// Thick polyline with rounded joins. Used instead of LineRenderer because LineRenderer distorts
    /// when a segment is shorter than its width, and arrow bodies always have such segments.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    sealed class Strip : MonoBehaviour
    {
        const int DiscSides = 24;

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> triangles = new List<int>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector3> points = new List<Vector3>();
        Mesh mesh;
        Color color;
        float width;
        bool roundStart, roundEnd;

        public static Strip Create(string name, Transform parent, Color color, float width, int order,
            bool roundStart = false, bool roundEnd = false)
        {
            var strip = new GameObject(name).AddComponent<Strip>();
            strip.transform.SetParent(parent, false);
            strip.mesh = new Mesh();
            strip.mesh.MarkDynamic();
            strip.GetComponent<MeshFilter>().sharedMesh = strip.mesh;
            var r = strip.GetComponent<MeshRenderer>();
            r.sharedMaterial = Shapes.FlatMaterial;
            r.sortingOrder = order;
            strip.color = color;
            strip.width = width;
            strip.roundStart = roundStart;
            strip.roundEnd = roundEnd;
            return strip;
        }

        public bool Visible
        {
            get => GetComponent<MeshRenderer>().enabled;
            set => GetComponent<MeshRenderer>().enabled = value;
        }

        public Color Color
        {
            set { color = value; Build(); }
        }

        public float Width
        {
            set { width = value; Build(); }
        }

        public void SetPoints(params Vector3[] path) => SetPoints((IReadOnlyList<Vector3>)path);

        public void SetPoints(IReadOnlyList<Vector3> path)
        {
            points.Clear();
            for (int i = 0; i < path.Count; i++) points.Add(path[i]);
            Build();
        }

        void Build()
        {
            vertices.Clear();
            triangles.Clear();
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0) AddSegment(points[i - 1], points[i]);
                bool round = i == 0 ? roundStart : i != points.Count - 1 || roundEnd;
                if (round) AddDisc(points[i]);
            }
            colors.Clear();
            // Sprites convert colors to Linear automatically; a hand-built mesh must convert them manually to match.
            Color shown = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
            for (int i = 0; i < vertices.Count; i++) colors.Add(shown);

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        void AddSegment(Vector3 a, Vector3 b)
        {
            Vector3 dir = (b - a).normalized;
            Vector3 side = new Vector3(-dir.y, dir.x) * (width / 2);
            int v = vertices.Count;
            vertices.Add(a + side);
            vertices.Add(b + side);
            vertices.Add(b - side);
            vertices.Add(a - side);
            AddTriangle(v, v + 1, v + 2);
            AddTriangle(v, v + 2, v + 3);
        }

        void AddDisc(Vector3 center)
        {
            int v = vertices.Count;
            vertices.Add(center);
            for (int i = 0; i < DiscSides; i++)
            {
                float angle = -i * 2 * Mathf.PI / DiscSides;
                vertices.Add(center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (width / 2));
                AddTriangle(v, v + 1 + i, v + 1 + (i + 1) % DiscSides);
            }
        }

        void AddTriangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        void OnDestroy() => Destroy(mesh);
    }
}
