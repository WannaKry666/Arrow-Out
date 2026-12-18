using System;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Board visuals drawn in code, plus the frost on the timer. The rest of the UI uses image files in Art/UI.</summary>
    static class Shapes
    {
        const int Size = 128;

        static Sprite circle, rounded, triangle, frost;
        static Material flatMaterial;

        public static Sprite Circle => circle ? circle : circle = Draw(p => 1 - p.magnitude, 0);

        /// <summary>Rounded square, 9-slice scalable.</summary>
        public static Sprite Rounded => rounded ? rounded : rounded = Draw(p =>
        {
            const float r = 0.5f;
            var q = new Vector2(Mathf.Max(Mathf.Abs(p.x) - (1 - r), 0), Mathf.Max(Mathf.Abs(p.y) - (1 - r), 0));
            return r - q.magnitude;
        }, Size / 4 + 2);

        /// <summary>Triangle pointing right.</summary>
        public static Sprite Triangle => triangle ? triangle : triangle = Draw(p =>
            Mathf.Min(p.x + 1, (1 - p.x) * 0.447f - Mathf.Abs(p.y) * 0.894f), 0);

        /// <summary>
        /// Frost for a rounded card, 9-slice scalable: icy edges fading toward a clear middle, a small ice crystal in each corner.
        /// </summary>
        public static Sprite Frost => frost ? frost : frost = Draw(p =>
        {
            const float r = 0.5f, band = 0.3f, opacity = 0.9f;
            var q = new Vector2(Mathf.Max(Mathf.Abs(p.x) - (1 - r), 0), Mathf.Max(Mathf.Abs(p.y) - (1 - r), 0));
            float inside = r - q.magnitude; // distance in from the rounded edge
            if (inside <= 0) return inside;
            float ice = opacity * Mathf.Pow(Mathf.Clamp01(1 - inside / band), 1.6f);
            // Six-armed crystal in the corner.
            var c = new Vector2(Mathf.Sign(p.x), Mathf.Sign(p.y)) * 0.7f;
            float crystal = -1;
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3;
                var arm = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.1f;
                crystal = Mathf.Max(crystal, Capsule(p, c - arm, c + arm, 0.02f));
            }
            float alpha = Mathf.Max(ice, Mathf.Clamp01(crystal * Size / 2) * 0.95f);
            // Draw turns the value back into alpha; the edge stays smooth.
            return Mathf.Min(alpha, Mathf.Clamp01(inside * Size / 2)) * 2f / Size;
        }, 36);

        static float Capsule(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            float k = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return radius - (p - Vector2.Lerp(a, b, k)).magnitude;
        }

        public static Material FlatMaterial =>
            flatMaterial ? flatMaterial : flatMaterial = new Material(Shader.Find("Sprites/Default"));

        public static SpriteRenderer NewSprite(string name, Transform parent, Sprite sprite, Color color, int order)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent, false);
            r.sprite = sprite;
            r.color = color;
            r.sortingOrder = order;
            return r;
        }

        /// <param name="inside">Positive inside the shape, negative outside; coordinates from -1 to 1.</param>
        static Sprite Draw(Func<Vector2, float> inside, int border)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2((x + 0.5f) / Size * 2 - 1, (y + 0.5f) / Size * 2 - 1);
                    float alpha = Mathf.Clamp01(inside(p) * Size / 2);
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one / 2, Size, 0,
                SpriteMeshType.FullRect, Vector4.one * border);
        }
    }
}
