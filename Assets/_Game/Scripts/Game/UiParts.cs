using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Co khung vào phần màn hình không bị tai thỏ hay thanh vuốt che.</summary>
    sealed class SafeArea : MonoBehaviour
    {
        Rect applied;

        /// <summary>Vùng an toàn tính theo tỉ lệ màn hình, 0 tới 1.</summary>
        public static Rect Normalized
        {
            get
            {
                Rect safe = Screen.safeArea;
                if (Screen.width <= 0 || Screen.height <= 0) return new Rect(0, 0, 1, 1);
                return new Rect(safe.x / Screen.width, safe.y / Screen.height,
                    safe.width / Screen.width, safe.height / Screen.height);
            }
        }

        void OnEnable() => Apply();

        void Update()
        {
            if (applied != Normalized) Apply();
        }

        void Apply()
        {
            applied = Normalized;
            var rect = (RectTransform)transform;
            rect.anchorMin = applied.min;
            rect.anchorMax = applied.max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Nút lún xuống khi nhấn và kêu khi bấm.</summary>
    sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        Button button;

        void Awake() => button = GetComponent<Button>();

        void OnDisable() => transform.localScale = Vector3.one;

        public void OnPointerDown(PointerEventData e)
        {
            if (button.interactable) transform.localScale = Vector3.one * 0.94f;
        }

        public void OnPointerUp(PointerEventData e) => transform.localScale = Vector3.one;

        public void OnPointerClick(PointerEventData e)
        {
            if (button.interactable) Sfx.Play(Sfx.Click);
        }
    }

    /// <summary>Hai nút bật tắt âm thanh và rung.</summary>
    sealed class SettingsRow : MonoBehaviour
    {
        Text sound, vibration;

        public Button SoundButton { get; private set; }
        public Button VibrationButton { get; private set; }

        public static SettingsRow Create(Transform parent)
        {
            RectTransform rect = Ui.NewRect(parent, "Settings", new Vector2(0.5f, 0), new Vector2(0, 130),
                new Vector2(960, 110));
            var row = rect.gameObject.AddComponent<SettingsRow>();
            row.SoundButton = NewToggle(rect, "Sound", -240, out row.sound);
            row.VibrationButton = NewToggle(rect, "Vibration", 240, out row.vibration);
            row.SoundButton.onClick.AddListener(() =>
            {
                Settings.Sound = !Settings.Sound;
                row.Refresh();
            });
            row.VibrationButton.onClick.AddListener(() =>
            {
                Settings.Vibration = !Settings.Vibration;
                row.Refresh();
                Haptics.Vibrate();
            });
            row.Refresh();
            return row;
        }

        static Button NewToggle(Transform parent, string name, float x, out Text label)
        {
            Button button = Ui.NewButton(parent, name, "", Vector2.one / 2, new Vector2(x, 0), new Vector2(440, 110),
                out label);
            button.image.color = Palette.Panel;
            label.fontSize = 44;
            return button;
        }

        // Hàng này có ở hai màn hình nên đọc lại mỗi khi hiện ra.
        void OnEnable()
        {
            if (sound) Refresh();
        }

        void Refresh()
        {
            Show(sound, "Âm thanh", Settings.Sound);
            Show(vibration, "Rung", Settings.Vibration);
        }

        static void Show(Text label, string name, bool on)
        {
            label.text = $"{name}: {(on ? "Bật" : "Tắt")}";
            label.color = on ? Palette.Ink : Palette.Muted;
        }
    }
}
