using System;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Mọi hình trong game đều vẽ bằng code, không dùng file ảnh.</summary>
    static class Shapes
    {
        const int Size = 128;

        static Sprite circle, rounded, heart, triangle, hand, handOutline;
        static Material flatMaterial;

        public static Sprite Circle => circle ? circle : circle = Draw(p => 1 - p.magnitude, 0);

        /// <summary>Ô vuông bo góc, co giãn 9 mảnh.</summary>
        public static Sprite Rounded => rounded ? rounded : rounded = Draw(p =>
        {
            const float r = 0.5f;
            var q = new Vector2(Mathf.Max(Mathf.Abs(p.x) - (1 - r), 0), Mathf.Max(Mathf.Abs(p.y) - (1 - r), 0));
            return r - q.magnitude;
        }, Size / 4 + 2);

        public static Sprite Heart => heart ? heart : heart = Draw(p =>
        {
            // Hình vuông xoay 45 độ, hai cạnh trên gắn hai nửa hình tròn.
            const float half = 0.55f, diagonal = 0.7071f;
            float x = Mathf.Abs(p.x), y = p.y + 0.05f;
            float square = half - Mathf.Max(Mathf.Abs(x + y), Mathf.Abs(x - y)) * diagonal;
            float lobe = half - new Vector2(x - half * diagonal, y - half * diagonal).magnitude;
            return Mathf.Max(square, lobe);
        }, 0);

        /// <summary>Tam giác có mũi chỉ sang phải.</summary>
        public static Sprite Triangle => triangle ? triangle : triangle = Draw(p =>
            Mathf.Min(p.x + 1, (1 - p.x) * 0.447f - Mathf.Abs(p.y) * 0.894f), 0);

        /// <summary>Khoảng cách từ tâm hình bàn tay lên đầu ngón trỏ, khi hình rộng 1 đơn vị.</summary>
        public const float HandTip = 0.42f;

        /// <summary>Bàn tay chỉ lên trên.</summary>
        public static Sprite Hand => hand ? hand : hand = Draw(HandShape, 0);

        public static Sprite HandOutline => handOutline ? handOutline : handOutline = Draw(p => HandShape(p) + 0.07f, 0);

        static float HandShape(Vector2 p)
        {
            float finger = Capsule(p, new Vector2(-0.05f, 0.7f), new Vector2(-0.05f, -0.2f), 0.14f);
            float thumb = Capsule(p, new Vector2(-0.5f, -0.05f), new Vector2(-0.2f, -0.45f), 0.13f);
            float knuckles = Capsule(p, new Vector2(0.18f, 0.02f), new Vector2(0.4f, -0.04f), 0.15f);
            float palm = Capsule(p, new Vector2(0.06f, -0.3f), new Vector2(0.12f, -0.5f), 0.38f);
            return Mathf.Max(Mathf.Max(finger, thumb), Mathf.Max(knuckles, palm));
        }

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

        /// <param name="inside">Dương ở trong hình, âm ở ngoài; tọa độ từ -1 tới 1.</param>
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
