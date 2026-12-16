using System;
using System.Collections.Generic;
using ArrowOut.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Màn hình chọn màn. Số nút lấy từ danh sách file nên có thêm file là có thêm nút.</summary>
    sealed class LevelMenu : MonoBehaviour
    {
        const int Columns = 3;

        readonly List<Button> buttons = new List<Button>();
        RectTransform content;

        public IReadOnlyList<Button> Buttons => buttons;
        public bool Visible => gameObject.activeSelf;

        public static LevelMenu Create(Transform canvas)
        {
            RectTransform cover = Ui.NewCover(canvas, "LevelMenu");
            var menu = cover.parent.gameObject.AddComponent<LevelMenu>();
            Ui.NewText(cover, "Title", 130, new Vector2(0.5f, 1), new Vector2(0, -230), new Vector2(1000, 180)).text =
                "Arrow Out";
            Ui.NewText(cover, "Subtitle", 56, new Vector2(0.5f, 1), new Vector2(0, -370), new Vector2(1000, 90)).text =
                "Chọn màn";

            SettingsRow.Create(cover);

            // Vùng cuộn, để nhiều màn vẫn vừa.
            RectTransform view = Ui.NewRect(cover, "Scroll", Vector2.zero, Vector2.zero, Vector2.zero);
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(0, 220);
            view.offsetMax = new Vector2(0, -470);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = Color.clear; // để kéo được ở khoảng trống

            menu.content = Ui.NewRect(view, "Content", new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            menu.content.pivot = new Vector2(0.5f, 1);
            var grid = menu.content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(290, 290);
            grid.spacing = new Vector2(40, 40);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            var fitter = menu.content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = view;
            scroll.content = menu.content;
            return menu;
        }

        public void Show(IReadOnlyList<LevelFile> levels, Action<int> play)
        {
            foreach (Button b in buttons) Destroy(b.gameObject);
            buttons.Clear();
            for (int i = 0; i < levels.Count; i++)
            {
                int index = i;
                bool open = Progress.IsUnlocked(levels, i);
                bool won = Progress.IsWon(levels[i]);
                Button button = Ui.NewButton(content, levels[i].FileName, (i + 1).ToString(), Vector2.zero,
                    Vector2.zero, Vector2.zero, out Text number);
                number.fontSize = 120;
                number.rectTransform.anchoredPosition = new Vector2(0, 35);
                button.image.color = won ? Palette.Won : Palette.Button;
                button.interactable = open;
                button.onClick.AddListener(() => play(index));

                Text caption = Ui.NewText(button.transform, "Caption", 38, new Vector2(0.5f, 0), new Vector2(0, 62),
                    new Vector2(270, 60));
                caption.text = open ? levels[i].Data.name : "Chưa mở";
                caption.color = Color.white;
                buttons.Add(button);
            }
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
