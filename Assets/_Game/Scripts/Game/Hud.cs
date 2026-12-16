using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Đồng hồ, tim, nút tạm dừng và bảng thông báo. Bố cục nằm trong prefab Hud.</summary>
    sealed class Hud : MonoBehaviour
    {
        [Header("Trong ván")]
        [SerializeField] Text levelName;
        [SerializeField] Text time, tip, hintLabel;
        [SerializeField] Button pauseButton, hintButton;
        [SerializeField] Color timeColor, timeWarningColor;

        [Header("Tim")]
        [SerializeField] RectTransform heartRow;
        [SerializeField] Image heartPrefab;
        [SerializeField] Color heartColor, heartLostColor;

        [Header("Bảng thông báo")]
        [SerializeField] GameObject overlay;
        [SerializeField] Text title, message, actionLabel;
        [SerializeField] Button actionButton, menuButton;
        [SerializeField] SettingsRow overlaySettings;

        readonly List<Image> hearts = new List<Image>();
        int shownHearts;

        public Button PauseButton => pauseButton;
        public Button ActionButton => actionButton;
        public Button HintButton => hintButton;
        public Button MenuButton => menuButton;
        public SettingsRow OverlaySettings => overlaySettings;
        public bool OverlayVisible => overlay.activeSelf;
        public string OverlayTitle => title.text;

        public void SetLevel(string text, int heartCount, string tipText)
        {
            levelName.text = text;
            tip.text = tipText;
            shownHearts = heartCount;
            Samples.Clear(heartRow);
            hearts.Clear();
            for (int i = 0; i < heartCount; i++) hearts.Add(Instantiate(heartPrefab, heartRow));
        }

        public void SetStatus(float secondsLeft, int heartsLeft)
        {
            // Làm tròn lên để chỉ hiện 0:00 khi thật sự hết giờ.
            int s = Mathf.CeilToInt(secondsLeft);
            time.text = $"{s / 60}:{s % 60:00}";
            time.color = secondsLeft <= GameConfig.Current.warningSeconds ? timeWarningColor : timeColor;
            for (int i = 0; i < hearts.Count; i++) hearts[i].color = i < heartsLeft ? heartColor : heartLostColor;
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
            hintButton.interactable = usable;
        }

        public void ShowOverlay(string titleText, string messageText, string actionText, UnityAction action,
            UnityAction openMenu)
        {
            title.text = titleText;
            message.text = messageText;
            actionLabel.text = actionText;
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(action);
            menuButton.onClick.RemoveAllListeners();
            menuButton.onClick.AddListener(openMenu);
            overlay.SetActive(true);
            StartCoroutine(Tween.Pop(title.transform, 0.6f, 0.35f));
        }

        public void HideOverlay() => overlay.SetActive(false);
    }
}
