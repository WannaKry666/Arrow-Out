using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    enum OverlayKind { OutOfHearts, OutOfTime, Paused, Exit }

    /// <summary>
    /// Top bar (exit, timer, hearts, settings), level number and the message panel for losing, pausing and leaving.
    /// Winning has its own <see cref="WinPanel"/>. The layout lives in the Hud prefab.
    /// </summary>
    sealed class Hud : MonoBehaviour
    {
        [Header("In play")]
        [Tooltip("Số màn, căn giữa dưới hàng trên cùng")]
        [SerializeField] Text levelName;
        [Tooltip("Số giây còn lại trên thẻ đồng hồ")]
        [SerializeField] Text time;
        [Tooltip("Lời nhắc của màn, hiện trên bảng")]
        [SerializeField] Text tip;
        [Tooltip("Số lượt gợi ý còn lại")]
        [SerializeField] Text hintCount;
        [Tooltip("Số lượt dừng giờ còn lại")]
        [SerializeField] Text freezeCount;
        [Tooltip("Chữ trên nút dừng giờ; khi đang dừng thì đếm lùi số giây")]
        [SerializeField] Text freezeLabel;
        [Tooltip("Thẻ chứa lời nhắc, ẩn khi màn không có lời nhắc")]
        [SerializeField] GameObject tipCard;
        [Tooltip("Nút thoát ở góc trái trên: dừng giờ và hỏi có thoát màn không")]
        [SerializeField] Button exitButton;
        [Tooltip("Nút cài đặt ở góc phải trên: dừng giờ và mở bảng tạm dừng")]
        [SerializeField] Button pauseButton;
        [Tooltip("Nút gợi ý: làm sáng mũi tên nên gỡ")]
        [SerializeField] Button hintButton;
        [Tooltip("Nút dừng giờ")]
        [SerializeField] Button freezeButton;
        [Tooltip("Màu nút gợi ý khi còn bấm được")]
        [SerializeField] ToyColor hintColor;
        [Tooltip("Màu nút dừng giờ khi còn bấm được")]
        [SerializeField] ToyColor freezeColor;
        [Tooltip("Màu nút gợi ý và dừng giờ khi không bấm được")]
        [SerializeField, FormerlySerializedAs("hintEmptyColor")] ToyColor boosterEmptyColor;

        [Header("Timer card")]
        [Tooltip("Mặt trên của thẻ đồng hồ")]
        [SerializeField] Image timeFace;
        [Tooltip("Cạnh đáy của thẻ đồng hồ, nảy theo từng giây")]
        [SerializeField] Image timeEdge;
        [Tooltip("Biểu tượng đồng hồ, đổi màu cùng số giây")]
        [SerializeField] Image timeIcon;
        [Tooltip("Màu thẻ đồng hồ lúc bình thường")]
        [SerializeField] ToyColor timeCardColor;
        [Tooltip("Màu thẻ đồng hồ khi sắp hết giờ (xem warningSeconds trong GameConfig)")]
        [SerializeField] ToyColor timeCardWarningColor;
        [Tooltip("Màu thẻ đồng hồ khi đang dừng giờ")]
        [SerializeField] ToyColor timeCardFrozenColor;
        [Tooltip("Màu chữ và biểu tượng đồng hồ lúc bình thường")]
        [SerializeField] Color timeColor;
        [Tooltip("Màu chữ và biểu tượng đồng hồ khi sắp hết giờ")]
        [SerializeField] Color timeWarningColor;
        [Tooltip("Màu chữ và biểu tượng đồng hồ khi đang dừng giờ")]
        [SerializeField] Color timeFrozenColor;

        [Header("Hearts")]
        [Tooltip("Hàng chứa các trái tim")]
        [SerializeField] RectTransform heartRow;
        [Tooltip("Mẫu một trái tim, nhân bản theo số tim của màn")]
        [SerializeField] Image heartPrefab;
        [Tooltip("Màu tim còn")]
        [SerializeField] Color heartColor;
        [Tooltip("Màu tim đã mất")]
        [SerializeField] Color heartLostColor;

        [Header("Message panel")]
        [Tooltip("Lớp phủ chứa bảng thông báo thua, tạm dừng, thoát")]
        [SerializeField] GameObject overlay;
        [Tooltip("Tiêu đề bảng thông báo, ví dụ \"Hết giờ!\"")]
        [SerializeField] Text title;
        [Tooltip("Dòng mô tả dưới tiêu đề")]
        [SerializeField] Text message;
        [Tooltip("Chữ trên nút chính, ví dụ \"Chơi tiếp\" hoặc \"Chơi lại\"")]
        [SerializeField] Text actionLabel;
        [Tooltip("Nút chính của bảng thông báo")]
        [SerializeField] Button actionButton;
        [Tooltip("Nút quay về màn hình chính")]
        [SerializeField] Button menuButton;
        [Tooltip("Chữ trên nút quay về màn hình chính")]
        [SerializeField] Text menuLabel;
        [Tooltip("Nút mở cài đặt, chỉ hiện lúc tạm dừng")]
        [SerializeField] Button settingsButton;
        [Tooltip("Thẻ bảng thông báo, đổi chiều cao theo việc có nút Cài đặt hay không")]
        [SerializeField] RectTransform card;
        [Tooltip("Mặt trên của thẻ thông báo")]
        [SerializeField] Image cardFace;
        [Tooltip("Cạnh đáy của thẻ thông báo")]
        [SerializeField] Image cardEdge;
        [Tooltip("Biểu tượng trên đầu thẻ, đổi theo kiểu thông báo")]
        [SerializeField] Image overlayIcon;
        [Tooltip("Màu và biểu tượng khi hết tim")]
        [SerializeField] OverlayLook outOfHeartsLook;
        [Tooltip("Màu và biểu tượng khi hết giờ")]
        [SerializeField] OverlayLook outOfTimeLook;
        [Tooltip("Màu và biểu tượng khi tạm dừng")]
        [SerializeField] OverlayLook pausedLook;
        [Tooltip("Màu và biểu tượng khi hỏi thoát màn")]
        [SerializeField] OverlayLook exitLook;
        [Tooltip("Chiều cao thẻ khi có nút Cài đặt")]
        [SerializeField] float cardHeightWithSettings;
        [Tooltip("Chiều cao thẻ khi không có nút Cài đặt")]
        [SerializeField] float cardHeight;

        [Serializable]
        struct OverlayLook
        {
            [Tooltip("Màu thẻ")] public ToyColor color;
            [Tooltip("Biểu tượng trên đầu thẻ")] public Sprite icon;
        }

        // Frost over the timer card while the clock is frozen, built in code (see Shapes.Frost).
        static readonly Color FrostColor = new Color(0.86f, 0.96f, 1f);
        const float FrostIn = 0.25f, ShatterSeconds = 0.45f;
        const int Shards = 6;

        readonly List<Image> hearts = new List<Image>();
        int shownHearts;
        Image frost;
        bool shownFrozen;
        Coroutine frostIn;

        public Button ExitButton => exitButton;
        public Button PauseButton => pauseButton;
        public Button ActionButton => actionButton;
        public Button HintButton => hintButton;
        public Button FreezeButton => freezeButton;
        public Button MenuButton => menuButton;
        public Button SettingsButton => settingsButton;
        public bool OverlayVisible => overlay.activeSelf;
        public string OverlayTitle => title.text;

        public void SetLevel(string text, int heartCount, string tipText)
        {
            levelName.text = text;
            tip.text = tipText;
            tipCard.SetActive(!string.IsNullOrEmpty(tipText));
            shownHearts = heartCount;
            ClearFrost();
            Samples.Clear(heartRow);
            hearts.Clear();
            for (int i = 0; i < heartCount; i++) hearts.Add(Instantiate(heartPrefab, heartRow));
        }

        public void SetStatus(float secondsLeft, int heartsLeft, bool frozen)
        {
            // Round up so 0:00 only shows when time has truly run out.
            int s = Mathf.CeilToInt(secondsLeft);
            time.text = $"{s / 60}:{s % 60:00}";
            PaintClock(secondsLeft, frozen);
            ShowFrost(frozen);
            for (int i = 0; i < hearts.Count; i++) hearts[i].color = i < heartsLeft ? heartColor : heartLostColor;
            if (heartsLeft < shownHearts) PunchLostHearts(heartsLeft);
        }

        void PaintClock(float secondsLeft, bool frozen)
        {
            bool warning = !frozen && secondsLeft <= GameConfig.Current.warningSeconds;
            time.color = timeIcon.color = frozen ? timeFrozenColor : warning ? timeWarningColor : timeColor;
            (frozen ? timeCardFrozenColor : warning ? timeCardWarningColor : timeCardColor).Paint(timeFace, timeEdge);
            // Bounce at the start of each second, still while the timer is frozen.
            float beat = warning ? secondsLeft - Mathf.Floor(secondsLeft) : 0;
            timeEdge.transform.localScale = Vector3.one * (1 + 0.08f * beat * beat);
        }

        /// <summary>Ice forms on the timer card when the clock freezes and shatters when it runs again.</summary>
        void ShowFrost(bool frozen)
        {
            if (frozen == shownFrozen)
            {
                if (frozen && frostIn == null) frost.color = FrostAlpha(0.85f + 0.15f * Mathf.Sin(Time.time * 3));
                return;
            }
            shownFrozen = frozen;
            if (!frost) frost = NewFrost();
            if (frostIn != null) StopCoroutine(frostIn);
            frostIn = null;
            if (frozen)
            {
                frost.gameObject.SetActive(true);
                frostIn = StartCoroutine(FormFrost());
            }
            else
            {
                frost.gameObject.SetActive(false);
                if (isActiveAndEnabled) StartCoroutine(Shatter());
            }
        }

        /// <summary>Removes the frost at once, without shattering, for a new level.</summary>
        void ClearFrost()
        {
            if (frostIn != null) StopCoroutine(frostIn);
            frostIn = null;
            shownFrozen = false;
            if (frost) frost.gameObject.SetActive(false);
        }

        /// <summary>The button shrinks and springs back, when a booster is pressed.</summary>
        public void Punch(Button button)
        {
            if (button.interactable && isActiveAndEnabled) StartCoroutine(Tween.Pop(button.transform, 0.85f, 0.25f));
        }

        static Color FrostAlpha(float a) => new Color(FrostColor.r, FrostColor.g, FrostColor.b, a);

        Image NewFrost()
        {
            var image = new GameObject("Frost", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(timeFace.transform, false);
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            image.sprite = Shapes.Frost;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.55f; // corners as round as the card's
            image.raycastTarget = false;
            image.gameObject.SetActive(false);
            return image;
        }

        IEnumerator FormFrost()
        {
            StartCoroutine(Tween.Pop(frost.transform, 1.15f, 0.3f));
            for (float t = 0; t < FrostIn; t += Time.deltaTime)
            {
                frost.color = FrostAlpha(t / FrostIn);
                yield return null;
            }
            frost.color = FrostAlpha(1);
            frostIn = null;
        }

        /// <summary>Ice pieces fly off the card, fall and fade.</summary>
        IEnumerator Shatter()
        {
            RectTransform card = timeFace.rectTransform;
            Vector2 size = card.rect.size;
            var pieces = new Image[Shards];
            var speed = new Vector2[Shards];
            var spin = new float[Shards];
            for (int i = 0; i < Shards; i++)
            {
                var piece = new GameObject("Shard", typeof(RectTransform)).AddComponent<Image>();
                piece.transform.SetParent(card, false);
                piece.sprite = Shapes.Triangle;
                piece.raycastTarget = false;
                piece.color = FrostAlpha(0.95f);
                float side = UnityEngine.Random.Range(0.14f, 0.24f) * size.y;
                piece.rectTransform.sizeDelta = new Vector2(side, side * UnityEngine.Random.Range(0.5f, 0.9f));
                // Spread around the card's edge, flying outward.
                float angle = (i + UnityEngine.Random.Range(-0.3f, 0.3f)) * 2 * Mathf.PI / Shards;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                piece.rectTransform.anchoredPosition = Vector2.Scale(dir, size * 0.42f);
                piece.rectTransform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(0f, 360f));
                speed[i] = dir * UnityEngine.Random.Range(1.2f, 2f) * size.y + Vector2.up * 0.8f * size.y;
                spin[i] = UnityEngine.Random.Range(-540f, 540f);
                pieces[i] = piece;
            }
            for (float t = 0; t < ShatterSeconds; t += Time.deltaTime)
            {
                float fade = 1 - t / ShatterSeconds;
                for (int i = 0; i < Shards; i++)
                {
                    speed[i] += Vector2.down * 6 * size.y * Time.deltaTime;
                    pieces[i].rectTransform.anchoredPosition += speed[i] * Time.deltaTime;
                    pieces[i].rectTransform.Rotate(0, 0, spin[i] * Time.deltaTime);
                    pieces[i].color = FrostAlpha(0.95f * fade);
                }
                yield return null;
            }
            foreach (Image piece in pieces) Destroy(piece.gameObject);
        }

        void PunchLostHearts(int heartsLeft)
        {
            for (int i = heartsLeft; i < shownHearts; i++) StartCoroutine(Tween.Pop(hearts[i].transform, 1.8f, 0.35f));
            shownHearts = heartsLeft;
        }

        /// <param name="usable">Whether a hint can be used now. When not, the button stays pressable to open the shop.</param>
        public void SetHints(int hintsLeft, bool usable)
        {
            hintCount.text = hintsLeft.ToString();
            (usable ? hintColor : boosterEmptyColor).Paint(hintButton);
        }

        /// <param name="frozenFor">Seconds the timer stays frozen; above 0 the button is locked and counts down.
        /// With none left the button stays pressable to open the shop.</param>
        public void SetFreezes(int freezesLeft, float frozenFor)
        {
            bool frozen = frozenFor > 0;
            freezeCount.text = freezesLeft.ToString();
            freezeLabel.text = frozen ? GameText.Get(GameText.FreezeCountdown, Mathf.CeilToInt(frozenFor)) : GameText.Get(GameText.FreezeLabel);
            freezeButton.interactable = !frozen;
            (frozen || freezesLeft > 0 ? freezeColor : boosterEmptyColor).Paint(freezeButton);
        }

        /// <param name="menuText">Text on the menu button; null shows the usual "Menu".</param>
        public void ShowOverlay(OverlayKind kind, string titleText, string messageText, string actionText,
            UnityAction action, UnityAction openMenu, string menuText = null)
        {
            OverlayLook look = LookOf(kind);
            look.color.Paint(cardFace, cardEdge);
            overlayIcon.sprite = look.icon;
            overlayIcon.color = look.color.face;
            bool paused = kind == OverlayKind.Paused;
            settingsButton.gameObject.SetActive(paused);
            card.sizeDelta = new Vector2(card.sizeDelta.x, paused ? cardHeightWithSettings : cardHeight);

            title.text = titleText;
            message.text = messageText;
            actionLabel.text = actionText;
            menuLabel.text = menuText ?? GameText.Get(GameText.Menu);
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(action);
            menuButton.onClick.RemoveAllListeners();
            menuButton.onClick.AddListener(openMenu);
            overlay.SetActive(true);
            StartCoroutine(Tween.Pop(card, 0.8f, 0.35f));
        }

        OverlayLook LookOf(OverlayKind kind)
        {
            switch (kind)
            {
                case OverlayKind.OutOfHearts: return outOfHeartsLook;
                case OverlayKind.OutOfTime: return outOfTimeLook;
                case OverlayKind.Exit: return exitLook;
                default: return pausedLook;
            }
        }

        public void HideOverlay() => overlay.SetActive(false);
    }
}
