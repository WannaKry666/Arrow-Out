using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Lựa chọn của người chơi, nhớ qua các lần mở game.</summary>
    static class Settings
    {
        public static bool Sound
        {
            get => PlayerPrefs.GetInt("sound", 1) == 1;
            set => PlayerPrefs.SetInt("sound", value ? 1 : 0);
        }

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt("vibration", 1) == 1;
            set => PlayerPrefs.SetInt("vibration", value ? 1 : 0);
        }
    }

    /// <summary>Phát âm ngắn. Tên hằng là tên file trong Resources/Audio.</summary>
    static class Sfx
    {
        public const string Click = "click", Escape = "escape", Blocked = "blocked", Hint = "hint", Tick = "tick",
            Win = "win", Lose = "lose";

        // Nhiều nguồn xoay vòng để âm chồng nhau được và đổi cao độ không ảnh hưởng âm đang phát.
        static readonly AudioSource[] Sources = new AudioSource[6];
        static int next;

        /// <summary>Âm gần nhất đã phát, để test kiểm tra.</summary>
        internal static string LastPlayed { get; set; }

        public static void Play(string name, float pitch = 1)
        {
            if (!Settings.Sound) return;
            if (!Sources[0])
            {
                var holder = new GameObject("Sfx");
                Object.DontDestroyOnLoad(holder);
                for (int i = 0; i < Sources.Length; i++)
                {
                    Sources[i] = holder.AddComponent<AudioSource>();
                    Sources[i].playOnAwake = false;
                }
            }
            AudioSource source = Sources[next];
            next = (next + 1) % Sources.Length;
            source.pitch = pitch;
            source.PlayOneShot(Resources.Load<AudioClip>("Audio/" + name));
            LastPlayed = name;
        }
    }

    static class Haptics
    {
        /// <summary>Chỉ có tác dụng trên điện thoại. Unity tự thêm quyền VIBRATE khi thấy lời gọi này.</summary>
        public static void Vibrate()
        {
            if (!Settings.Vibration) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
