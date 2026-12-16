using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Các khối dựng giao diện dùng chung.</summary>
    static class Ui
    {
        static Font font;

        static Font Font => font ? font : font = Resources.Load<Font>("Fonts/Baloo2");

        public static RectTransform NewRect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform NewSafeArea(Transform parent)
        {
            RectTransform rect = NewRect(parent, "SafeArea", Vector2.zero, Vector2.zero, Vector2.zero);
            rect.gameObject.AddComponent<SafeArea>();
            return rect;
        }

        /// <summary>Tấm nền đục phủ kín màn hình, chặn cả cú nhấn. Trả về vùng an toàn bên trong để đặt nội dung.</summary>
        public static RectTransform NewCover(Transform parent, string name)
        {
            RectTransform rect = NewRect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            rect.gameObject.AddComponent<Image>().color = Palette.Background;
            return NewSafeArea(rect);
        }

        public static Text NewText(Transform parent, string name, int fontSize, Vector2 anchor, Vector2 position,
            Vector2 size)
        {
            var text = NewRect(parent, name, anchor, position, size).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.color = Palette.Ink;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button NewButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position,
            Vector2 size, out Text labelText)
        {
            RectTransform rect = NewRect(parent, name, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Shapes.Rounded;
            image.type = Image.Type.Sliced;
            image.color = Palette.Button;
            labelText = NewText(rect, "Label", 60, Vector2.one / 2, Vector2.zero, size);
            labelText.text = label;
            labelText.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image; // Unity chỉ tự gắn khi nút đang hiện
            rect.gameObject.AddComponent<PressFeedback>();
            return button;
        }
    }
}
