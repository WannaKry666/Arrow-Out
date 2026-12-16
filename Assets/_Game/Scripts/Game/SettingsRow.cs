using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Hai nút bật tắt âm thanh và rung.</summary>
    sealed class SettingsRow : MonoBehaviour
    {
        [SerializeField] Button soundButton, vibrationButton;
        [SerializeField] Text soundLabel, vibrationLabel;
        [SerializeField] Color onColor, offColor;

        public Button SoundButton => soundButton;

        void Awake()
        {
            soundButton.onClick.AddListener(() =>
            {
                Settings.Sound = !Settings.Sound;
                Refresh();
            });
            vibrationButton.onClick.AddListener(() =>
            {
                Settings.Vibration = !Settings.Vibration;
                Refresh();
                Haptics.Vibrate();
            });
        }

        // Hàng này có ở hai màn hình nên đọc lại mỗi khi hiện ra.
        void OnEnable() => Refresh();

        void Refresh()
        {
            Show(soundLabel, "Âm thanh", Settings.Sound);
            Show(vibrationLabel, "Rung", Settings.Vibration);
        }

        void Show(Text label, string title, bool on)
        {
            label.text = $"{title}: {(on ? "Bật" : "Tắt")}";
            label.color = on ? onColor : offColor;
        }
    }
}
