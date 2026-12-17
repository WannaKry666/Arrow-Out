using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Music and sound effects settings panel, opened from the menu or while paused.</summary>
    sealed class SettingsPanel : MonoBehaviour
    {
        [Tooltip("Thẻ bảng cài đặt, phóng lên khi mở")]
        [SerializeField] RectTransform card;
        [Tooltip("Công tắc bật tắt nhạc nền")]
        [SerializeField] Button musicSwitch;
        [Tooltip("Công tắc bật tắt âm thanh hiệu ứng")]
        [SerializeField] Button soundSwitch;
        [Tooltip("Nút đóng bảng cài đặt")]
        [SerializeField] Button closeButton;
        [Tooltip("Núm gạt của công tắc nhạc nền")]
        [SerializeField] RectTransform musicKnob;
        [Tooltip("Núm gạt của công tắc âm thanh")]
        [SerializeField] RectTransform soundKnob;
        [Tooltip("Núm gạt lệch khỏi giữa bao nhiêu"), SerializeField] float knobOffset;
        [Tooltip("Màu công tắc khi bật")]
        [SerializeField] ToyColor onColor;
        [Tooltip("Màu công tắc khi tắt")]
        [SerializeField] ToyColor offColor;

        public Button MusicSwitch => musicSwitch;
        public Button SoundSwitch => soundSwitch;
        public Button CloseButton => closeButton;
        public bool Visible => gameObject.activeSelf;

        void Awake()
        {
            musicSwitch.onClick.AddListener(() =>
            {
                Settings.Music = !Settings.Music;
                Music.Refresh();
                Refresh();
            });
            soundSwitch.onClick.AddListener(() =>
            {
                Settings.Sound = !Settings.Sound;
                Refresh();
            });
            closeButton.onClick.AddListener(Hide);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Refresh();
            StartCoroutine(Tween.Pop(card, 0.8f, 0.3f));
        }

        public void Hide() => gameObject.SetActive(false);

        void Refresh()
        {
            Show(musicSwitch, musicKnob, Settings.Music);
            Show(soundSwitch, soundKnob, Settings.Sound);
        }

        void Show(Button button, RectTransform knob, bool on)
        {
            (on ? onColor : offColor).Paint(button);
            knob.anchoredPosition = new Vector2(on ? knobOffset : -knobOffset, 0);
        }
    }
}
