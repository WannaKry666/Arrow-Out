using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Đồng hồ, tim, nút tạm dừng và bảng thông báo.</summary>
    sealed class Hud : MonoBehaviour
    {
        const float WarningSeconds = 10;

        readonly List<Image> hearts = new List<Image>();
        Text levelName, time, title, message, actionLabel, hintLabel, tip;
        int shownHearts;
        RectTransform heartRow;
        GameObject overlay;

        public Button PauseButton { get; private set; }
        public Button ActionButton { get; private set; }
        public Button HintButton { get; private set; }
        public Button MenuButton { get; private set; }
        public SettingsRow OverlaySettings { get; private set; }
        public bool OverlayVisible => overlay.activeSelf;
        public string OverlayTitle => title.text;

        public void Init(Camera cam)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();

            if (!EventSystem.current)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem));
                events.transform.SetParent(transform.parent, false);
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            RectTransform safe = Ui.NewSafeArea(transform);
            var top = new Vector2(0.5f, 1);
            levelName = Ui.NewText(safe, "LevelName", 48, top, new Vector2(0, -90), new Vector2(640, 80));
            time = Ui.NewText(safe, "Time", 104, top, new Vector2(0, -190), new Vector2(640, 140));

            tip = Ui.NewText(safe, "Tip", 46, top, new Vector2(0, -330), new Vector2(1000, 120));
            tip.lineSpacing = 0.8f;

            heartRow = Ui.NewRect(safe, "Hearts", new Vector2(0, 1), new Vector2(60, -130), new Vector2(300, 80));
            heartRow.pivot = new Vector2(0, 0.5f);
            var row = heartRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            PauseButton = Ui.NewButton(safe, "Pause", "II", new Vector2(1, 1), new Vector2(-110, -130),
                new Vector2(110, 110), out _);

            HintButton = Ui.NewButton(safe, "Hint", "", new Vector2(0.5f, 0), new Vector2(0, 130),
                new Vector2(420, 130), out hintLabel);

            // Che kín bảng để không thể dừng giờ rồi ngồi giải.
            RectTransform cover = Ui.NewCover(transform, "Overlay");
            overlay = cover.parent.gameObject;
            var middle = new Vector2(0.5f, 0.5f);
            title = Ui.NewText(cover, "Title", 120, middle, new Vector2(0, 240), new Vector2(1000, 180));
            message = Ui.NewText(cover, "Message", 56, middle, new Vector2(0, 90), new Vector2(1000, 120));
            ActionButton = Ui.NewButton(cover, "Action", "", middle, new Vector2(0, -110), new Vector2(520, 150),
                out actionLabel);
            MenuButton = Ui.NewButton(cover, "Menu", "Chọn màn", middle, new Vector2(0, -290), new Vector2(520, 150),
                out Text menuLabel);
            MenuButton.image.color = Palette.Panel;
            menuLabel.color = Palette.Ink;
            OverlaySettings = SettingsRow.Create(cover);
            overlay.SetActive(false);
        }

        public void SetLevel(string text, int heartCount, string tipText)
        {
            levelName.text = text;
            tip.text = tipText;
            shownHearts = heartCount;
            foreach (Image h in hearts) Destroy(h.gameObject);
            hearts.Clear();
            for (int i = 0; i < heartCount; i++)
            {
                var heart = Ui.NewRect(heartRow, "Heart", Vector2.zero, Vector2.zero, new Vector2(76, 76))
                    .gameObject.AddComponent<Image>();
                heart.sprite = Shapes.Heart;
                heart.raycastTarget = false;
                hearts.Add(heart);
            }
        }

        public void SetStatus(float secondsLeft, int heartsLeft)
        {
            // Làm tròn lên để chỉ hiện 0:00 khi thật sự hết giờ.
            int s = Mathf.CeilToInt(secondsLeft);
            time.text = $"{s / 60}:{s % 60:00}";
            time.color = secondsLeft <= WarningSeconds ? Palette.Warning : Palette.Ink;
            for (int i = 0; i < hearts.Count; i++)
                hearts[i].color = i < heartsLeft ? Palette.Heart : Palette.HeartLost;
            if (heartsLeft < shownHearts) PunchLostHearts(heartsLeft);
        }

        void PunchLostHearts(int heartsLeft)
        {
            for (int i = heartsLeft; i < shownHearts; i++) StartCoroutine(Tween.Pop(hearts[i].transform, 1.8f, 0.35f));
            shownHearts = heartsLeft;
        }

        /// <param name="usable">Nút còn bấm được không.</param>
        public void SetHints(int hintsLeft, bool usable)
        {
            hintLabel.text = $"Gợi ý ({hintsLeft})";
            HintButton.interactable = usable;
        }

        public void ShowOverlay(string titleText, string messageText, string actionText, UnityAction action,
            UnityAction openMenu)
        {
            title.text = titleText;
            message.text = messageText;
            actionLabel.text = actionText;
            ActionButton.onClick.RemoveAllListeners();
            ActionButton.onClick.AddListener(action);
            MenuButton.onClick.RemoveAllListeners();
            MenuButton.onClick.AddListener(openMenu);
            overlay.SetActive(true);
            StartCoroutine(Tween.Pop(title.transform, 0.6f, 0.35f));
        }

        public void HideOverlay() => overlay.SetActive(false);
    }
}
